using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using MOPS.SmartConcrete.OrderConstraints;
using MOPS.SmartConcrete.Permissions;
using MOPS.SmartConcrete.Supply.Dtos;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Uow;

namespace MOPS.SmartConcrete.Supply
{
    [Authorize(SmartConcretePermissions.Orders.Default)]
    public class SupplyAppService : ApplicationService, ISupplyAppService
    {
        private readonly IRepository<MaterialStock, Guid> _stockRepository;
        private readonly IRepository<SupplyOrder, Guid> _supplyRepository;
        private readonly SupplyPlanner _planner;
        private readonly SupplyRuntimeStatus _status;
        private readonly IConfiguration _configuration;
        private readonly IUnitOfWorkManager _unitOfWorkManager;

        public SupplyAppService(IRepository<MaterialStock, Guid> stockRepository, IRepository<SupplyOrder, Guid> supplyRepository,
            SupplyPlanner planner, SupplyRuntimeStatus status, IConfiguration configuration, IUnitOfWorkManager unitOfWorkManager)
        {
            _stockRepository = stockRepository;
            _supplyRepository = supplyRepository;
            _planner = planner;
            _status = status;
            _configuration = configuration;
            _unitOfWorkManager = unitOfWorkManager;
        }

        public async Task<List<MaterialStockDto>> GetStocks()
        {
            await _planner.EnsureStocksAsync();
            var stocks = await _stockRepository.GetListAsync();
            var pending = await _supplyRepository.GetListAsync(s =>
                s.State == SupplyOrderStates.Proposed || s.State == SupplyOrderStates.Sent || s.State == SupplyOrderStates.Confirmed || s.State == SupplyOrderStates.Delayed);
            return stocks.OrderBy(s => s.Name).Select(s =>
            {
                var proj = _status.Projections.FirstOrDefault(p => p.MaterialCode == s.Code);
                return new MaterialStockDto
                {
                    Id = s.Id, ProductId = s.ProductId, Code = s.Code, Name = s.Name, Unit = s.Unit, Quantity = s.Quantity,
                    ReorderPoint = s.ReorderPoint, MinOrderQty = s.MinOrderQty, AutoOrderMaxQty = s.AutoOrderMaxQty, LeadTimeDays = s.LeadTimeDays,
                    SupplierName = s.SupplierName, SupplierEmail = s.SupplierEmail, LastDeliveryAt = s.LastDeliveryAt,
                    CoveredUntil = proj?.CoveredUntil, ShortageDate = proj?.ShortageDate,
                    DemandInHorizon = proj == null ? null : proj.Days.Sum(d => d.Demand),
                    PendingOrders = pending.Count(p => p.MaterialStockId == s.Id),
                };
            }).ToList();
        }

        [Authorize(SmartConcretePermissions.Orders.Edit)]
        public async Task<MaterialStockDto> UpdateStock(Guid id, UpdateMaterialStockInput input)
        {
            var stock = await _stockRepository.GetAsync(id);
            stock.Quantity = input.Quantity;
            stock.ReorderPoint = input.ReorderPoint;
            stock.MinOrderQty = input.MinOrderQty;
            stock.AutoOrderMaxQty = input.AutoOrderMaxQty;
            stock.LeadTimeDays = Math.Max(0, input.LeadTimeDays);
            stock.SupplierName = input.SupplierName;
            stock.SupplierEmail = input.SupplierEmail;
            await _stockRepository.UpdateAsync(stock, autoSave: true);
            return (await GetStocks()).First(s => s.Id == id);
        }

        public async Task<List<SupplyOrderDto>> GetOrders(GetSupplyOrdersInput input)
        {
            var query = await _supplyRepository.GetQueryableAsync();
            if (!string.IsNullOrWhiteSpace(input.StateFilter))
                query = query.Where(s => s.State == input.StateFilter);
            var list = await AsyncExecuter.ToListAsync(query.OrderByDescending(s => s.CreationTime).Take(Math.Clamp(input.MaxResultCount, 1, 500)));
            return list.Select(ToDto).ToList();
        }

        [Authorize(SmartConcretePermissions.Orders.Edit)]
        public async Task<SupplyOrderDto> Approve(Guid id)
        {
            var order = await _supplyRepository.GetAsync(id);
            if (order.State != SupplyOrderStates.Proposed)
                throw new UserFriendlyException("Comanda nu mai este în așteptare.");
            await _planner.SendToSupplierAsync(order, OrderConstraintAppliers.Dispatcher);
            await _planner.NotifyAsync();
            return ToDto(order);
        }

        [Authorize(SmartConcretePermissions.Orders.Edit)]
        public async Task<SupplyOrderDto> Reject(Guid id)
        {
            var order = await _supplyRepository.GetAsync(id);
            order.Reject(OrderConstraintAppliers.Dispatcher);
            await _supplyRepository.UpdateAsync(order, autoSave: true);
            await _planner.NotifyAsync();
            return ToDto(order);
        }

        [Authorize(SmartConcretePermissions.Orders.Edit)]
        public async Task<SupplyOrderDto> MarkDelivered(Guid id)
        {
            var order = await _supplyRepository.GetAsync(id);
            order.MarkDelivered(Clock.Now);
            var stock = await _stockRepository.GetAsync(order.MaterialStockId);
            stock.Receive(order.ExpectedQuantity, Clock.Now);
            await _stockRepository.UpdateAsync(stock);
            await _supplyRepository.UpdateAsync(order, autoSave: true);
            await _planner.NotifyAsync();
            return ToDto(order);
        }

        [Authorize(SmartConcretePermissions.Orders.Edit)]
        public async Task<SupplyStatusDto> Run()
        {
            var outcome = await _planner.RunAsync("manual");
            if (!outcome.Success)
                throw new UserFriendlyException(outcome.Error ?? "Planificarea aprovizionării a eșuat.");
            return await GetStatus();
        }

        // demo: materialul cel mai consumat rămâne cu stoc pentru o zi; fiecare pas în UoW separat
        [Authorize(SmartConcretePermissions.Orders.Edit)]
        [UnitOfWork(IsDisabled = true)]
        public async Task<SupplyStatusDto> SeedDemo()
        {
            await _planner.EnsureStocksAsync();

            // închidem propunerile vechi, ca scenariul să fie reproductibil
            using (var uow = _unitOfWorkManager.Begin(requiresNew: true))
            {
                var stale = await _supplyRepository.GetListAsync(s => s.State == SupplyOrderStates.Proposed);
                foreach (var s in stale)
                {
                    s.Reject("demo");
                    await _supplyRepository.UpdateAsync(s);
                }
                await uow.CompleteAsync();
            }

            // proiecție proaspătă
            var initial = await _planner.RunAsync("demo: proiecție inițială", createOrders: false);
            if (!initial.Success)
                throw new UserFriendlyException(initial.Error ?? "Planificarea aprovizionării a eșuat.");
            var projections = _status.Projections;
            var heaviest = projections.OrderByDescending(p => p.Days.Sum(d => d.Demand)).FirstOrDefault();

            using (var uow = _unitOfWorkManager.Begin(requiresNew: true))
            {
                var stocks = await _stockRepository.GetListAsync();
                foreach (var s in stocks)
                {
                    var proj = projections.FirstOrDefault(p => p.MaterialCode == s.Code);
                    var demand = proj?.Days.Sum(d => d.Demand) ?? 0;
                    var daily = Math.Max(demand / Math.Max(_planner.HorizonDays, 1), 100);
                    if (heaviest != null && s.Code == heaviest.MaterialCode && demand > 0)
                    {
                        // ajunge pentru prima zi, nu și pentru a doua -> apare lipsa; comanda rămâne sub plafonul auto
                        var firstDay = proj!.Days.FirstOrDefault(d => d.Demand > 0);
                        s.Quantity = Math.Ceiling(((firstDay?.Demand ?? daily) + daily * 0.2m) / 100) * 100;
                        s.ReorderPoint = Math.Ceiling(daily * 0.5m / 100) * 100;
                        s.MinOrderQty = Math.Ceiling(daily / 500) * 500;
                        s.AutoOrderMaxQty = Math.Max(s.MinOrderQty * 6, Math.Ceiling(demand * 1.5m / s.MinOrderQty) * s.MinOrderQty);
                        s.LeadTimeDays = 1;
                    }
                    else
                    {
                        s.Quantity = Math.Ceiling(Math.Max(demand * 3, daily * 15) / 100) * 100;
                        s.ReorderPoint = Math.Ceiling(daily * 2 / 100) * 100;
                    }
                    await _stockRepository.UpdateAsync(s);
                }
                await uow.CompleteAsync();
            }

            var outcome = await _planner.RunAsync("demo");
            if (!outcome.Success)
                throw new UserFriendlyException(outcome.Error ?? "Planificarea aprovizionării a eșuat.");
            using (var uow = _unitOfWorkManager.Begin(requiresNew: true))
            {
                var status = await GetStatus();
                await uow.CompleteAsync();
                return status;
            }
        }

        public async Task<SupplyStatusDto> GetStatus()
        {
            var dto = new SupplyStatusDto
            {
                WorkerEnabled = _configuration.GetValue("Supply:WorkerEnabled", true),
                PollSeconds = _configuration.GetValue("Supply:PollSeconds", 60),
                Autonomy = _planner.Autonomy,
                HorizonDays = _planner.HorizonDays,
                LastRunAt = _status.LastRunAt,
                LastTrigger = _status.LastTrigger,
                LastError = _status.LastError,
                Mode = _status.Mode,
                FallbackReason = _status.FallbackReason,
                LastCreated = _status.LastCreated,
                LastAutoSent = _status.LastAutoSent,
                Projections = _status.Projections,
                Trace = _status.Trace,
            };
            foreach (var state in new[] { SupplyOrderStates.Proposed, SupplyOrderStates.Sent, SupplyOrderStates.Confirmed,
                         SupplyOrderStates.Delayed, SupplyOrderStates.Rejected, SupplyOrderStates.Delivered })
                dto.Counts[state] = (int)await _supplyRepository.CountAsync(s => s.State == state);
            return dto;
        }

        private static SupplyOrderDto ToDto(SupplyOrder o) => new()
        {
            Id = o.Id, MaterialStockId = o.MaterialStockId, MaterialCode = o.MaterialCode, MaterialName = o.MaterialName, Unit = o.Unit,
            Quantity = o.Quantity, NeededBy = o.NeededBy, OrderBy = o.OrderBy, SupplierName = o.SupplierName, SupplierEmail = o.SupplierEmail,
            State = o.State, Reason = o.Reason,
            AffectedOrders = string.IsNullOrWhiteSpace(o.AffectedOrders) ? new() : o.AffectedOrders.Split(", ").ToList(),
            Decision = o.Decision,
            DecisionReasons = string.IsNullOrWhiteSpace(o.DecisionReasons) ? new() : o.DecisionReasons.Split('\n').ToList(),
            SentBy = o.SentBy, Mode = o.Mode, MessageSubject = o.MessageSubject, MessageBody = o.MessageBody, OutboundMessageId = o.OutboundMessageId,
            SentAt = o.SentAt, ReplyMessageId = o.ReplyMessageId, SupplierOutcome = o.SupplierOutcome, ConfirmedDate = o.ConfirmedDate,
            ConfirmedQty = o.ConfirmedQty, SupplierNote = o.SupplierNote, DeliveredAt = o.DeliveredAt, CreationTime = o.CreationTime,
        };
    }
}
