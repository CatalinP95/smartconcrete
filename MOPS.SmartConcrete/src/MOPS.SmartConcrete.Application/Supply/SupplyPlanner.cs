using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MOPS.SmartConcrete.Agents;
using MOPS.SmartConcrete.Mailbox;
using MOPS.SmartConcrete.Orders;
using MOPS.SmartConcrete.ProductBillOfMaterials;
using MOPS.SmartConcrete.Products;
using MOPS.SmartConcrete.Supply.Dtos;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace MOPS.SmartConcrete.Supply
{
    public sealed record SupplyRunOutcome(bool Success, int Created, int AutoSent, string? Error);

    // agentul de aprovizionare: consum (rețete × volume) - stoc - livrări așteptate -> proiecție și comenzi
    public class SupplyPlanner : ITransientDependency
    {
        private readonly IRepository<MaterialStock, Guid> _stockRepository;
        private readonly IRepository<SupplyOrder, Guid> _supplyRepository;
        private readonly IRepository<ProductBillOfMaterial, Guid> _bomRepository;
        private readonly IRepository<Product, Guid> _productRepository;
        private readonly IRepository<OutboundMessage, Guid> _outboundRepository;
        private readonly AgentAnalysisService _analysis;
        private readonly PlanningAgentClient _client;
        private readonly OutboundMailer _mailer;
        private readonly IUnitOfWorkManager _unitOfWorkManager;
        private readonly IAsyncQueryableExecuter _asyncExecuter;
        private readonly IConfiguration _configuration;
        private readonly IClock _clock;
        private readonly IHubContext<OrdersHub> _hubContext;
        private readonly SupplyRuntimeStatus _status;
        private readonly ILogger<SupplyPlanner> _logger;

        public SupplyPlanner(
            IRepository<MaterialStock, Guid> stockRepository,
            IRepository<SupplyOrder, Guid> supplyRepository,
            IRepository<ProductBillOfMaterial, Guid> bomRepository,
            IRepository<Product, Guid> productRepository,
            IRepository<OutboundMessage, Guid> outboundRepository,
            AgentAnalysisService analysis,
            PlanningAgentClient client,
            OutboundMailer mailer,
            IUnitOfWorkManager unitOfWorkManager,
            IAsyncQueryableExecuter asyncExecuter,
            IConfiguration configuration,
            IClock clock,
            IHubContext<OrdersHub> hubContext,
            SupplyRuntimeStatus status,
            ILogger<SupplyPlanner> logger)
        {
            _stockRepository = stockRepository;
            _supplyRepository = supplyRepository;
            _bomRepository = bomRepository;
            _productRepository = productRepository;
            _outboundRepository = outboundRepository;
            _analysis = analysis;
            _client = client;
            _mailer = mailer;
            _unitOfWorkManager = unitOfWorkManager;
            _asyncExecuter = asyncExecuter;
            _configuration = configuration;
            _clock = clock;
            _hubContext = hubContext;
            _status = status;
            _logger = logger;
        }

        public bool Autonomy => _configuration.GetValue("Supply:Autonomy", true);
        public int HorizonDays => Math.Clamp(_configuration.GetValue("Supply:HorizonDays", 7), 1, 30);
        public string PlantName => _configuration["Supply:PlantName"] ?? "SmartConcrete";

        // materialele din rețete au nevoie de rând de stoc; lipsă -> valori implicite
        public async Task EnsureStocksAsync(CancellationToken cancellationToken = default)
        {
            using var uow = _unitOfWorkManager.Begin(requiresNew: true);
            var bomQuery = await _bomRepository.WithDetailsAsync(x => x.ToConsumeFk, x => x.MeasuringUnitFk);
            var bom = await _asyncExecuter.ToListAsync(bomQuery);
            var existing = (await _stockRepository.GetListAsync(cancellationToken: cancellationToken)).Select(s => s.ProductId).ToHashSet();
            var orders = (await _analysis.GetOpenOrdersAsync(_clock.Now)).Where(o => o.Date.Date >= _clock.Now.Date).ToList();
            foreach (var group in bom.Where(b => b.ToConsumeFk != null).GroupBy(b => b.ToConsumeId))
            {
                if (existing.Contains(group.Key))
                    continue;
                var product = group.First().ToConsumeFk!;
                var unit = group.First().MeasuringUnitFk?.Name ?? "";
                var demand = orders.Sum(o => group.Where(b => b.ToProduceId == o.ProductId).Sum(b => b.Qtty * o.RequestVolume));
                var daily = Math.Max(demand / Math.Max(HorizonDays, 1), 100);
                var lot = RoundUp(daily, 500);
                await _stockRepository.InsertAsync(new MaterialStock
                {
                    ProductId = product.Id,
                    Code = product.Code ?? product.Name,
                    Name = product.Name,
                    Unit = Unit(unit),
                    Quantity = RoundUp(Math.Max(demand * 2, daily * 10), 100),
                    ReorderPoint = RoundUp(daily * 2, 100),
                    MinOrderQty = lot,
                    AutoOrderMaxQty = lot * 6,
                    LeadTimeDays = 2,
                    SupplierName = $"Furnizor {product.Name.Split(' ')[0]}",
                    SupplierEmail = $"comenzi@{Slug(product.Name.Split(' ')[0])}-furnizor.local",
                }, autoSave: true, cancellationToken);
            }
            await uow.CompleteAsync(cancellationToken);
        }

        // createOrders = false: doar proiecția (pentru Stoc demo)
        public async Task<SupplyRunOutcome> RunAsync(string trigger, CancellationToken cancellationToken = default, bool createOrders = true)
        {
            try
            {
                await EnsureStocksAsync(cancellationToken);
                using var uow = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
                var today = _clock.Now.Date;
                var stocks = await _stockRepository.GetListAsync(cancellationToken: cancellationToken);
                var bom = await _bomRepository.GetListAsync(cancellationToken: cancellationToken);
                var orders = (await _analysis.GetOpenOrdersAsync(_clock.Now))
                    .Where(o => o.Date.Date >= today && o.Date.Date < today.AddDays(HorizonDays)).ToList();
                var pending = await _supplyRepository.GetListAsync(s =>
                    s.State == SupplyOrderStates.Proposed || s.State == SupplyOrderStates.Sent ||
                    s.State == SupplyOrderStates.Confirmed || s.State == SupplyOrderStates.Delayed, cancellationToken: cancellationToken);

                var byProduct = stocks.ToDictionary(s => s.ProductId);
                var demand = new Dictionary<(string Date, string Code), (decimal Qty, HashSet<string> Orders)>();
                foreach (var o in orders)
                {
                    foreach (var row in bom.Where(b => b.ToProduceId == o.ProductId))
                    {
                        if (!byProduct.TryGetValue(row.ToConsumeId, out var stock))
                            continue;
                        var key = (o.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), stock.Code);
                        var current = demand.TryGetValue(key, out var d) ? d : (0m, new HashSet<string>());
                        current.Item2.Add(o.OrderCode);
                        demand[key] = (current.Item1 + row.Qtty * o.RequestVolume, current.Item2);
                    }
                }

                var request = new SupplyPlanRequestJson(
                    today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), HorizonDays,
                    stocks.Select(s => new MaterialStateJson(s.Code, s.Name, s.Unit, s.Quantity, s.ReorderPoint, s.MinOrderQty, s.AutoOrderMaxQty,
                        s.LeadTimeDays, s.SupplierName ?? "", s.SupplierEmail ?? "")).ToList(),
                    demand.Select(kv => new MaterialDemandJson(kv.Key.Date, kv.Key.Code, Math.Round(kv.Value.Qty, 1), kv.Value.Orders.OrderBy(x => x).ToList())).ToList(),
                    pending.Select(p => new IncomingSupplyJson(p.MaterialCode, p.ExpectedQuantity,
                        p.ExpectedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), p.State)).ToList(),
                    Autonomy, true, PlantName);

                var call = await _client.PlanSupplyAsync(request);
                _status.LastRunAt = _clock.Now;
                _status.LastTrigger = trigger;
                if (!call.Success || call.Value == null)
                {
                    _status.LastError = call.Error;
                    return new SupplyRunOutcome(false, 0, 0, call.Error);
                }
                var plan = call.Value;
                _status.LastError = null;
                _status.Mode = plan.Mode;
                _status.FallbackReason = plan.FallbackReason;
                _status.Trace = AgentAnalysisService.ToTrace(plan.Trace);
                _status.Projections = plan.Projections.Select(p => new MaterialProjectionDto
                {
                    MaterialCode = p.MaterialCode, MaterialName = p.MaterialName, Unit = p.Unit, ShortageDate = p.ShortageDate, CoveredUntil = p.CoveredUntil,
                    Days = p.Days.Select(d => new ProjectionDayDto { Date = d.Date, StockStart = d.StockStart, Demand = d.Demand, Incoming = d.Incoming, StockEnd = d.StockEnd }).ToList(),
                }).ToList();

                int created = 0, autoSent = 0;
                var proposedForDispatcher = new List<SupplyOrder>();
                foreach (var p in createOrders ? plan.Proposals : new List<SupplyProposalJson>())
                {
                    var stock = stocks.FirstOrDefault(s => s.Code == p.MaterialCode);
                    if (stock == null)
                        continue;
                    var neededBy = DateTime.ParseExact(p.NeededBy, "yyyy-MM-dd", CultureInfo.InvariantCulture);
                    // nu dublăm o comandă deja în curs pentru același material
                    if (pending.Any(x => x.MaterialStockId == stock.Id && Math.Abs((x.NeededBy.Date - neededBy).TotalDays) <= 2))
                        continue;

                    var order = new SupplyOrder
                    {
                        MaterialStockId = stock.Id,
                        MaterialCode = stock.Code,
                        MaterialName = stock.Name,
                        Unit = stock.Unit,
                        Quantity = p.Qty,
                        NeededBy = neededBy,
                        OrderBy = DateTime.ParseExact(p.OrderBy, "yyyy-MM-dd", CultureInfo.InvariantCulture),
                        SupplierName = p.SupplierName,
                        SupplierEmail = p.SupplierEmail,
                        Reason = p.Reason,
                        AffectedOrders = p.AffectedOrders.Count > 0 ? string.Join(", ", p.AffectedOrders) : null,
                        Decision = p.Decision,
                        DecisionReasons = p.DecisionReasons.Count > 0 ? string.Join("\n", p.DecisionReasons) : null,
                        Mode = plan.Mode,
                        MessageSubject = p.MessageSubject,
                        MessageBody = p.MessageBody,
                    };
                    await _supplyRepository.InsertAsync(order, autoSave: true, cancellationToken);
                    created++;
                    if (Autonomy && p.Decision == OrderConstraints.OrderConstraintDecisions.Auto)
                    {
                        await SendToSupplierAsync(order, OrderConstraints.OrderConstraintAppliers.Agent, cancellationToken);
                        autoSent++;
                    }
                    else
                    {
                        proposedForDispatcher.Add(order);
                    }
                }

                if (proposedForDispatcher.Count > 0 && !string.IsNullOrWhiteSpace(_mailer.DispatcherEmail))
                {
                    var sb = new StringBuilder();
                    sb.AppendLine("Agentul de aprovizionare a propus comenzi care așteaptă aprobarea:");
                    sb.AppendLine();
                    foreach (var o in proposedForDispatcher)
                    {
                        sb.AppendLine($"- {o.MaterialName}: {o.Quantity:0} {o.Unit}, livrare până pe {o.NeededBy:dd.MM.yyyy}, furnizor {o.SupplierName}");
                        sb.AppendLine($"    {o.Reason}");
                        foreach (var r in (o.DecisionReasons ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries))
                            sb.AppendLine($"    motiv: {r}");
                    }
                    sb.AppendLine();
                    sb.AppendLine("Deschideți „Plan și aprovizionare” în SmartConcrete pentru a aproba sau respinge.");
                    var alert = new OutboundMessage
                    {
                        Kind = OutboundMessageKinds.DispatcherAlert,
                        ToAddress = _mailer.DispatcherEmail,
                        ToName = "Dispecerat",
                        Subject = $"[SmartConcrete] Aprovizionare: {proposedForDispatcher.Count} comenzi așteaptă aprobarea",
                        Body = sb.ToString(),
                        SentAt = _clock.Now,
                    };
                    await _mailer.SendAsync(alert);
                    await _outboundRepository.InsertAsync(alert, autoSave: true, cancellationToken);
                }

                _status.LastCreated = created;
                _status.LastAutoSent = autoSent;
                await uow.CompleteAsync(cancellationToken);
                if (created > 0)
                    await NotifyAsync();
                return new SupplyRunOutcome(true, created, autoSent, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Planificarea aprovizionării a eșuat");
                _status.LastRunAt = _clock.Now;
                _status.LastTrigger = trigger;
                _status.LastError = ex.Message;
                return new SupplyRunOutcome(false, 0, 0, ex.Message);
            }
        }

        // trimite emailul și marchează Trimisa
        public async Task SendToSupplierAsync(SupplyOrder order, string by, CancellationToken cancellationToken = default)
        {
            var message = new OutboundMessage
            {
                Kind = OutboundMessageKinds.SupplierOrder,
                ToAddress = order.SupplierEmail,
                ToName = order.SupplierName,
                Subject = string.IsNullOrWhiteSpace(order.MessageSubject) ? $"Comandă {order.MaterialName}" : order.MessageSubject,
                Body = (order.MessageBody ?? "").Trim() + $"\n\nReferință comandă: {order.Id:N}\nStația de betoane {PlantName}",
                SentAt = _clock.Now,
            };
            await _mailer.SendAsync(message);
            await _outboundRepository.InsertAsync(message, autoSave: true, cancellationToken);
            order.MarkSent(by, message.Id, _clock.Now);
            await _supplyRepository.UpdateAsync(order, autoSave: true, cancellationToken);
        }

        public async Task NotifyAsync()
        {
            try { await _hubContext.Clients.All.SendAsync("SupplyUpdated"); }
            catch (Exception ex) { _logger.LogWarning(ex, "Notificarea SignalR a eșuat"); }
        }

        private static decimal RoundUp(decimal value, int step) => Math.Ceiling(value / step) * step;

        private static string Unit(string name) => name.ToLowerInvariant() switch
        {
            "kilograme" => "kg",
            "litri" => "l",
            "tone" => "t",
            _ => name,
        };

        private static string Slug(string text)
        {
            var normalized = text.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (var ch in normalized)
            {
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark)
                    continue;
                sb.Append(char.IsLetterOrDigit(ch) ? char.ToLowerInvariant(ch) : '-');
            }
            return sb.ToString().Trim('-');
        }
    }
}
