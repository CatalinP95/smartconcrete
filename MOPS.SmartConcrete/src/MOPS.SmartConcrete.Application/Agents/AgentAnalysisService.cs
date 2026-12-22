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
using MOPS.SmartConcrete.Orders;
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
        // True doar pentru workerul de fundal: agenții pot marca modificări ca „auto”.
        public bool Autonomy { get; set; }
        // Dacă LLM-ul nu răspunde, serviciul Python trece pe reguli în loc să dea eroare.
        public bool Fallback { get; set; } = true;
        public Guid? InboundMessageId { get; set; }
        // Comenzile deschise, dacă apelantul le-a încărcat deja.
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

    // Puntea dintre SmartConcrete și serviciul Python cu agenți: construiește contextul (comenzile deschise,
    // constrângerile active, expeditorul), apelează POST /analyze și salvează propunerile ca OrderConstraint.
    // Folosit și de ecranul manual „Mesaje clienți”, și de workerul care procesează mesajele sosite singure.
    public class AgentAnalysisService : ITransientDependency
    {
        // Serviciul Python poate dura câteva zeci de secunde (mai multe apeluri LLM).
        private static readonly HttpClient _agentClient = new() { Timeout = TimeSpan.FromSeconds(180) };
        private static readonly HttpClient _healthClient = new() { Timeout = TimeSpan.FromSeconds(3) };
        private static readonly JsonSerializerOptions _snakeCase = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

        private readonly IRepository<Order, Guid> _orderRepository;
        private readonly IRepository<OrderConstraint, Guid> _constraintRepository;
        private readonly IConfiguration _configuration;
        private readonly IAsyncQueryableExecuter _asyncExecuter;

        public AgentAnalysisService(
            IRepository<Order, Guid> orderRepository,
            IRepository<OrderConstraint, Guid> constraintRepository,
            IConfiguration configuration,
            IAsyncQueryableExecuter asyncExecuter)
        {
            _orderRepository = orderRepository;
            _constraintRepository = constraintRepository;
            _configuration = configuration;
            _asyncExecuter = asyncExecuter;
        }

        public string ServiceUrl => (_configuration["AgentService:Url"] ?? "http://localhost:8000").TrimEnd('/');

        // Comenzile trimise agenților drept context: de ieri până peste 21 de zile, fără cele anulate sau finalizate.
        public async Task<List<Order>> GetOpenOrdersAsync(DateTime receivedAt)
        {
            var from = receivedAt.Date.AddDays(-1);
            var to = receivedAt.Date.AddDays(21);
            var query = await _orderRepository.WithDetailsAsync(x => x.ClientListsFk, x => x.AddressFk, x => x.ProductFk, x => x.StatusFk);
            return await _asyncExecuter.ToListAsync(query.Where(o =>
                o.Date >= from && o.Date <= to &&
                (o.StatusFk == null || (o.StatusFk.Code != "AN" && o.StatusFk.Code != "FZ"))));
        }

        public async Task<List<OrderConstraint>> GetActiveConstraintsAsync(IEnumerable<Order> orders)
        {
            var orderIds = orders.Select(o => o.Id).ToList();
            if (orderIds.Count == 0)
                return new List<OrderConstraint>();
            return await _constraintRepository.GetListAsync(c =>
                c.State == OrderConstraintStates.Active && c.OrderId != null && orderIds.Contains(c.OrderId.Value));
        }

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
                orders.Select(o => new AgentOrder(
                    o.OrderCode,
                    o.ClientListsFk?.NumeClient ?? "",
                    o.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    o.Time,
                    o.RequestVolume,
                    o.ProductFk?.Name ?? "",
                    o.AddressFk == null ? "" : $"{o.AddressFk.Street} {o.AddressFk.No}".Trim())).ToList(),
                active.Select(c => new AgentActiveConstraint(
                    c.Id.ToString(), c.OrderCode ?? "", c.Type, c.Description ?? "")).ToList(),
                true,
                context.Channel,
                context.Subject,
                context.Sender == null ? null : new AgentSenderJson(context.Sender.Email, context.Sender.Name, context.Sender.Client, context.Sender.ClientOrderCodes),
                context.Autonomy);

            AgentResponse? response;
            try
            {
                var url = $"{ServiceUrl}/analyze?mode={Uri.EscapeDataString(mode)}&fallback={(context.Fallback ? "true" : "false")}";
                var http = await _agentClient.PostAsJsonAsync(url, request, _snakeCase);
                if (!http.IsSuccessStatusCode)
                {
                    result.Error = $"Serviciul de agenți a răspuns {(int)http.StatusCode}: {await http.Content.ReadAsStringAsync()}";
                    return result;
                }
                response = await http.Content.ReadFromJsonAsync<AgentResponse>(_snakeCase);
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
            result.Trace = (response.Trace ?? new List<AgentTraceStep>()).Select(t => new TraceStepDto
            {
                Agent = t.Agent, Title = t.Title, Detail = t.Detail ?? "", LlmCalls = t.LlmCalls, DurationMs = t.DurationMs,
            }).ToList();
            return result;
        }

        public async Task<AgentHealth?> GetHealthAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                return await _healthClient.GetFromJsonAsync<AgentHealth>($"{ServiceUrl}/health", _snakeCase, cancellationToken);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                return null;
            }
        }

        private static DateTime? ParseDate(string? value, string format) =>
            DateTime.TryParseExact(value, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;

        // Contractul JSON cu serviciul Python (python/agents/schemas.py), în snake_case.
        private record AgentOrder(string OrderCode, string Client, string Date, string? Time, decimal Volume, string Product, string Address);
        private record AgentActiveConstraint(string Id, string OrderCode, string Type, string Description);
        private record AgentSenderJson(string? Email, string? Name, string? Client, List<string> ClientOrderCodes);
        private record AgentRequest(string Message, string ReceivedAt, List<AgentOrder> Orders, List<AgentActiveConstraint> ActiveConstraints,
            bool DraftReply, string Channel, string? Subject, AgentSenderJson? Sender, bool Autonomy);
        private record AgentUsage(int LlmCalls, int InputTokens, int OutputTokens);
        private record AgentTraceStep(string Agent, string Title, string? Detail, int LlmCalls, int DurationMs);
        private record AgentProposal(string Type, string? OrderCode, bool OrderFound, string? NewDate, string? NewTime, decimal? NewVolume,
            string? Description, string? Evidence, string? ResolvesConstraintId, string? LastResponsibleMoment, List<string> Warnings,
            string? Decision, List<string>? DecisionReasons);
        private record AgentResponse(string Mode, List<AgentProposal> Proposals, string? ReplyDraft, AgentUsage Usage, int LatencyMs,
            List<AgentTraceStep>? Trace, string? FallbackReason);
    }
}
