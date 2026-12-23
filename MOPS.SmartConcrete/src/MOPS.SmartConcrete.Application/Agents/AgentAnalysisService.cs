using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using MOPS.SmartConcrete.Mailbox.Dtos;
using MOPS.SmartConcrete.OrderConstraints;
using MOPS.SmartConcrete.OrderConstraints.Dtos;
using MOPS.SmartConcrete.Orders;
using MOPS.SmartConcrete.OrderXStations;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;

namespace MOPS.SmartConcrete.Agents
{
    public sealed record AgentSender(string? Email, string? Name, string? Client, List<string> ClientOrderCodes);

    public sealed record AgentHealth(string Status, string? Endpoint, string? Model, bool? ApiKeySet);

    public class AgentAnalysisContext
    {
        public string Message { get; set; } = string.Empty;
        public DateTime ReceivedAt { get; set; }
        public string? Mode { get; set; }
        public string Channel { get; set; } = "manual";
        public string? Subject { get; set; }
        public AgentSender? Sender { get; set; }
        // doar workerul poate aplica automat
        public bool Autonomy { get; set; }
        // dacă LLM-ul nu răspunde, serviciul Python trece pe reguli
        public bool Fallback { get; set; } = true;
        public Guid? InboundMessageId { get; set; }
        // comenzile deschise, dacă le avem deja
        public List<Order>? Orders { get; set; }
    }

    public class AgentAnalysisResult
    {
        public bool Success { get; set; }
        public string? Error { get; set; }
        public string Mode { get; set; } = string.Empty;
        public string? ReplyDraft { get; set; }
        public string? FallbackReason { get; set; }
        public int LlmCalls { get; set; }
        public int InputTokens { get; set; }
        public int OutputTokens { get; set; }
        public int LatencyMs { get; set; }
        public List<TraceStepDto> Trace { get; set; } = new();
        public List<OrderConstraint> Constraints { get; set; } = new();
        public List<Order> Orders { get; set; } = new();
    }

    // legătura cu serviciul Python: construiește contextul, apelează /analyze și salvează propunerile
    public class AgentAnalysisService : ITransientDependency
    {
        // poate dura (mai multe apeluri LLM)
        internal static readonly HttpClient AgentClient = new() { Timeout = TimeSpan.FromSeconds(180) };
        private static readonly HttpClient _healthClient = new() { Timeout = TimeSpan.FromSeconds(3) };
        internal static readonly JsonSerializerOptions SnakeCase = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

        private readonly IRepository<Order, Guid> _orderRepository;
        private readonly IRepository<OrderConstraint, Guid> _constraintRepository;
        private readonly IRepository<OrderXStation, Guid> _orderXStationRepository;
        private readonly CapacityProvider _capacity;
        private readonly IConfiguration _configuration;
        private readonly IAsyncQueryableExecuter _asyncExecuter;

        public AgentAnalysisService(
            IRepository<Order, Guid> orderRepository,
            IRepository<OrderConstraint, Guid> constraintRepository,
            IRepository<OrderXStation, Guid> orderXStationRepository,
            CapacityProvider capacity,
            IConfiguration configuration,
            IAsyncQueryableExecuter asyncExecuter)
        {
            _orderRepository = orderRepository;
            _constraintRepository = constraintRepository;
            _orderXStationRepository = orderXStationRepository;
            _capacity = capacity;
            _configuration = configuration;
            _asyncExecuter = asyncExecuter;
        }

        public string ServiceUrl => (_configuration["AgentService:Url"] ?? "http://localhost:8000").TrimEnd('/');

        // comenzile deschise de ieri până peste 21 de zile
        public async Task<List<Order>> GetOpenOrdersAsync(DateTime receivedAt)
        {
            var from = receivedAt.Date.AddDays(-1);
            var to = receivedAt.Date.AddDays(21);
            var query = await _orderRepository.WithDetailsAsync(x => x.ClientListsFk, x => x.AddressFk, x => x.ProductFk, x => x.StatusFk);
            return await _asyncExecuter.ToListAsync(query.Where(o =>
                o.Date >= from && o.Date <= to &&
                (o.StatusFk == null || (o.StatusFk.Code != "AN" && o.StatusFk.Code != "FZ"))));
        }

        // restricțiile active + negocierile în curs
        public async Task<List<OrderConstraint>> GetActiveConstraintsAsync(IEnumerable<Order> orders)
        {
            var orderIds = orders.Select(o => o.Id).ToList();
            if (orderIds.Count == 0)
                return new List<OrderConstraint>();
            return await _constraintRepository.GetListAsync(c =>
                (c.State == OrderConstraintStates.Active || c.State == OrderConstraintStates.Negotiating)
                && c.OrderId != null && orderIds.Contains(c.OrderId.Value));
        }

        // stația fiecărei comenzi (prima din OrderXStation)
        public async Task<Dictionary<Guid, string>> GetStationCodesAsync(IEnumerable<Order> orders)
        {
            var ids = orders.Select(o => o.Id).ToList();
            var result = new Dictionary<Guid, string>();
            if (ids.Count == 0)
                return result;
            var query = await _orderXStationRepository.WithDetailsAsync(x => x.StationFk);
            var rows = await _asyncExecuter.ToListAsync(query.Where(x => x.OrderId != null && ids.Contains(x.OrderId.Value) && x.StationFk != null)
                .Select(x => new { OrderId = x.OrderId!.Value, Code = x.StationFk!.Code, x.CreationTime }));
            foreach (var row in rows.OrderBy(r => r.CreationTime))
                result.TryAdd(row.OrderId, row.Code);
            return result;
        }

        public static bool NeedsPump(Order o) =>
            !string.IsNullOrWhiteSpace(o.Pump) && !string.Equals(o.Pump.Trim(), "NU", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(o.Pump.Trim(), "0", StringComparison.Ordinal);

        internal async Task<List<AgentOrder>> BuildAgentOrdersAsync(List<Order> orders)
        {
            var stations = await GetStationCodesAsync(orders);
            return orders.Select(o => new AgentOrder(
                o.OrderCode,
                o.ClientListsFk?.NumeClient ?? "",
                o.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                o.Time,
                o.RequestVolume,
                o.ProductFk?.Name ?? "",
                o.AddressFk == null ? "" : $"{o.AddressFk.Street} {o.AddressFk.No}".Trim(),
                stations.GetValueOrDefault(o.Id, ""),
                NeedsPump(o))).ToList();
        }

        internal async Task<AgentCapacityModel?> GetCapacityJsonAsync() =>
            _capacity.Enabled ? CapacityProvider.ToJson(await _capacity.GetAsync()) : null;

        public async Task<AgentAnalysisResult> AnalyzeAsync(AgentAnalysisContext context)
        {
            var result = new AgentAnalysisResult();
            if (string.IsNullOrWhiteSpace(context.Message))
            {
                result.Error = "Mesajul este gol.";
                return result;
            }

            var mode = context.Mode ?? _configuration["AgentService:Mode"] ?? "multi_agent";
            var orders = context.Orders ?? await GetOpenOrdersAsync(context.ReceivedAt);
            result.Orders = orders;
            var active = await GetActiveConstraintsAsync(orders);

            var request = new AgentRequest(
                context.Message,
                context.ReceivedAt.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture),
                await BuildAgentOrdersAsync(orders),
                active.Select(c => new AgentActiveConstraint(
                    c.Id.ToString(), c.OrderCode ?? "", c.Type, c.Description ?? "", c.State,
                    c.ProposedDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), c.ProposedTime,
                    ReadAlternatives(c.Alternatives).Select(a => new AgentSlot(a.Date, a.Time, a.Station ?? "", a.Note ?? "")).ToList())).ToList(),
                true,
                context.Channel,
                context.Subject,
                context.Sender == null ? null : new AgentSenderJson(context.Sender.Email, context.Sender.Name, context.Sender.Client, context.Sender.ClientOrderCodes),
                context.Autonomy,
                await GetCapacityJsonAsync());

            AgentResponse? response;
            try
            {
                var url = $"{ServiceUrl}/analyze?mode={Uri.EscapeDataString(mode)}&fallback={(context.Fallback ? "true" : "false")}";
                var http = await AgentClient.PostAsJsonAsync(url, request, SnakeCase);
                if (!http.IsSuccessStatusCode)
                {
                    result.Error = $"Serviciul de agenți a răspuns {(int)http.StatusCode}: {await http.Content.ReadAsStringAsync()}";
                    return result;
                }
                response = await http.Content.ReadFromJsonAsync<AgentResponse>(SnakeCase);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                result.Error = $"Serviciul de agenți nu răspunde ({ex.Message}). Porniți-l din python/agents.";
                return result;
            }

            if (response == null)
            {
                result.Error = "Răspuns gol de la serviciul de agenți.";
                return result;
            }

            var ordersByCode = orders.Where(o => o.OrderCode != null).GroupBy(o => o.OrderCode).ToDictionary(g => g.Key, g => g.First());
            foreach (var p in response.Proposals)
            {
                var order = p.OrderCode != null && ordersByCode.TryGetValue(p.OrderCode, out var o) ? o : null;
                var entity = new OrderConstraint
                {
                    OrderId = order?.Id,
                    OrderFk = order,
                    OrderCode = p.OrderCode,
                    Type = p.Type,
                    State = OrderConstraintStates.Proposed,
                    Description = p.Description,
                    SourceMessage = context.Message,
                    ReceivedAt = context.ReceivedAt,
                    ProposedDate = ParseDate(p.NewDate, "yyyy-MM-dd"),
                    ProposedTime = p.NewTime,
                    ProposedVolume = p.NewVolume,
                    Evidence = p.Evidence,
                    ResolvesConstraintId = Guid.TryParse(p.ResolvesConstraintId, out var resolved) ? resolved : null,
                    LastResponsibleMoment = ParseDate(p.LastResponsibleMoment, "yyyy-MM-ddTHH:mm"),
                    Warnings = p.Warnings.Count > 0 ? string.Join("\n", p.Warnings) : null,
                    Mode = response.Mode,
                    InboundMessageId = context.InboundMessageId,
                    Decision = p.Decision ?? OrderConstraintDecisions.Escalate,
                    DecisionReasons = p.DecisionReasons is { Count: > 0 } ? string.Join("\n", p.DecisionReasons) : null,
                    CapacityNote = p.Capacity == null ? null : (p.Capacity.Ok ? "Încape: " : "Depășit: ") + p.Capacity.Detail,
                    Alternatives = p.Alternatives is { Count: > 0 } ? WriteAlternatives(p.Alternatives.Select(a => new AlternativeSlotDto
                    {
                        Date = a.Date, Time = a.Time, Station = a.Station, Note = a.Note,
                    })) : null,
                };
                await _constraintRepository.InsertAsync(entity, autoSave: true);
                result.Constraints.Add(entity);
            }

            result.Success = true;
            result.Mode = response.Mode;
            result.ReplyDraft = response.ReplyDraft;
            result.FallbackReason = response.FallbackReason;
            result.LlmCalls = response.Usage.LlmCalls;
            result.InputTokens = response.Usage.InputTokens;
            result.OutputTokens = response.Usage.OutputTokens;
            result.LatencyMs = response.LatencyMs;
            result.Trace = ToTrace(response.Trace);
            return result;
        }

        public async Task<AgentHealth?> GetHealthAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                return await _healthClient.GetFromJsonAsync<AgentHealth>($"{ServiceUrl}/health", SnakeCase, cancellationToken);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                return null;
            }
        }

        internal static List<TraceStepDto> ToTrace(List<AgentTraceStep>? trace) =>
            (trace ?? new List<AgentTraceStep>()).Select(t => new TraceStepDto
            {
                Agent = t.Agent, Title = t.Title, Detail = t.Detail ?? "", LlmCalls = t.LlmCalls, DurationMs = t.DurationMs,
            }).ToList();

        public static List<AlternativeSlotDto> ReadAlternatives(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return new List<AlternativeSlotDto>();
            try { return JsonSerializer.Deserialize<List<AlternativeSlotDto>>(json) ?? new List<AlternativeSlotDto>(); }
            catch (JsonException) { return new List<AlternativeSlotDto>(); }
        }

        public static string WriteAlternatives(IEnumerable<AlternativeSlotDto> slots) => JsonSerializer.Serialize(slots.ToList());

        internal static DateTime? ParseDate(string? value, string format) =>
            DateTime.TryParseExact(value, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;
    }
}
