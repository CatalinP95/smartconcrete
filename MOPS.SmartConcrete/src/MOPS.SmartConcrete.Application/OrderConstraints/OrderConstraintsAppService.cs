using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Configuration;
using MOPS.SmartConcrete.OrderConstraints.Dtos;
using MOPS.SmartConcrete.Orders;
using MOPS.SmartConcrete.Permissions;
using MOPS.SmartConcrete.Statuses;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;

namespace MOPS.SmartConcrete.OrderConstraints
{
    [Authorize(SmartConcretePermissions.Orders.Default)]
    public class OrderConstraintsAppService : ApplicationService, IOrderConstraintsAppService
    {
        // Serviciul Python cu agenții poate dura câteva zeci de secunde (mai multe apeluri LLM).
        private static readonly HttpClient _agentClient = new() { Timeout = TimeSpan.FromSeconds(180) };
        private static readonly JsonSerializerOptions _snakeCase = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

        private readonly IRepository<OrderConstraint, Guid> _constraintRepository;
        private readonly IRepository<Order, Guid> _orderRepository;
        private readonly IRepository<Status, Guid> _statusRepository;
        private readonly IHubContext<OrdersHub> _hubContext;
        private readonly IConfiguration _configuration;

        public OrderConstraintsAppService(
            IRepository<OrderConstraint, Guid> constraintRepository,
            IRepository<Order, Guid> orderRepository,
            IRepository<Status, Guid> statusRepository,
            IHubContext<OrdersHub> hubContext,
            IConfiguration configuration)
        {
            _constraintRepository = constraintRepository;
            _orderRepository = orderRepository;
            _statusRepository = statusRepository;
            _hubContext = hubContext;
            _configuration = configuration;
        }

        public async Task<List<OrderConstraintDto>> GetAll(GetAllOrderConstraintsInput input)
        {
            var query = await _constraintRepository.WithDetailsAsync(x => x.OrderFk, x => x.OrderFk.ClientListsFk);
            if (!string.IsNullOrWhiteSpace(input.StateFilter))
                query = query.Where(x => x.State == input.StateFilter);

            var list = await AsyncExecuter.ToListAsync(query.OrderByDescending(x => x.CreationTime).Take(500));
            return list.Select(ToDto).ToList();
        }

        public async Task<AnalyzeMessageOutput> Analyze(AnalyzeMessageInput input)
        {
            var output = new AnalyzeMessageOutput();
            if (string.IsNullOrWhiteSpace(input.Message))
            {
                output.Error = "Mesajul este gol.";
                return output;
            }

            var receivedAt = input.ReceivedAt ?? Clock.Now;
            var mode = input.Mode ?? _configuration["AgentService:Mode"] ?? "multi_agent";

            // Contextul pentru agenți: comenzile deschise din fereastra apropiată și restricțiile lor active.
            var from = receivedAt.Date.AddDays(-1);
            var to = receivedAt.Date.AddDays(21);
            var orderQuery = await _orderRepository.WithDetailsAsync(x => x.ClientListsFk, x => x.AddressFk, x => x.ProductFk, x => x.StatusFk);
            var orders = await AsyncExecuter.ToListAsync(orderQuery.Where(o =>
                o.Date >= from && o.Date <= to &&
                (o.StatusFk == null || (o.StatusFk.Code != "AN" && o.StatusFk.Code != "FZ"))));

            var orderIds = orders.Select(o => o.Id).ToList();
            var active = await _constraintRepository.GetListAsync(c =>
                c.State == OrderConstraintStates.Active && c.OrderId != null && orderIds.Contains(c.OrderId.Value));

            var request = new AgentRequest(
                input.Message,
                receivedAt.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture),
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
                true);

            AgentResponse? response;
            try
            {
                var url = $"{_configuration["AgentService:Url"] ?? "http://localhost:8000"}/analyze?mode={Uri.EscapeDataString(mode)}";
                var http = await _agentClient.PostAsJsonAsync(url, request, _snakeCase);
                if (!http.IsSuccessStatusCode)
                {
                    output.Error = $"Serviciul de agenți a răspuns {(int)http.StatusCode}: {await http.Content.ReadAsStringAsync()}";
                    return output;
                }
                response = await http.Content.ReadFromJsonAsync<AgentResponse>(_snakeCase);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                output.Error = $"Serviciul de agenți nu răspunde ({ex.Message}). Porniți-l din python/agents.";
                return output;
            }

            if (response == null)
            {
                output.Error = "Răspuns gol de la serviciul de agenți.";
                return output;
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
                    SourceMessage = input.Message,
                    ReceivedAt = receivedAt,
                    ProposedDate = ParseDate(p.NewDate, "yyyy-MM-dd"),
                    ProposedTime = p.NewTime,
                    ProposedVolume = p.NewVolume,
                    Evidence = p.Evidence,
                    ResolvesConstraintId = Guid.TryParse(p.ResolvesConstraintId, out var resolved) ? resolved : null,
                    LastResponsibleMoment = ParseDate(p.LastResponsibleMoment, "yyyy-MM-ddTHH:mm"),
                    Warnings = p.Warnings.Count > 0 ? string.Join("\n", p.Warnings) : null,
                    Mode = response.Mode,
                };
                await _constraintRepository.InsertAsync(entity, autoSave: true);
                output.Proposals.Add(ToDto(entity));
            }

            output.Success = true;
            output.ReplyDraft = response.ReplyDraft;
            output.LlmCalls = response.Usage.LlmCalls;
            output.InputTokens = response.Usage.InputTokens;
            output.OutputTokens = response.Usage.OutputTokens;
            output.LatencyMs = response.LatencyMs;
            return output;
        }

        [Authorize(SmartConcretePermissions.Orders.Edit)]
        public async Task<OrderConstraintDto> Apply(Guid id)
        {
            var constraint = await _constraintRepository.GetAsync(id);
            var order = await _orderRepository.GetAsync(constraint.OrderId ?? Guid.Empty);

            Guid? cancelledStatusId = null;
            if (constraint.Type == OrderConstraintTypes.Cancel)
            {
                var statuses = await _statusRepository.WithDetailsAsync(x => x.StatusTypeFk);
                cancelledStatusId = (await AsyncExecuter.FirstOrDefaultAsync(
                    statuses.Where(s => s.Code == "AN" && s.StatusTypeFk.Code == "OR")))?.Id;
            }

            constraint.ApplyTo(order, cancelledStatusId);

            // O confirmare închide constrângerea activă pe care o rezolvă.
            if (constraint.Type == OrderConstraintTypes.Confirmation && constraint.ResolvesConstraintId != null)
            {
                var resolved = await _constraintRepository.FindAsync(constraint.ResolvesConstraintId.Value);
                if (resolved?.State == OrderConstraintStates.Active)
                {
                    resolved.Resolve(order);
                    await _constraintRepository.UpdateAsync(resolved);
                }
            }

            await _orderRepository.UpdateAsync(order);
            await _constraintRepository.UpdateAsync(constraint, autoSave: true);
            await _hubContext.Clients.All.SendAsync("DatabaseUpdated");
            return ToDto(constraint);
        }

        [Authorize(SmartConcretePermissions.Orders.Edit)]
        public async Task<OrderConstraintDto> Reject(Guid id)
        {
            var constraint = await _constraintRepository.GetAsync(id);
            constraint.Reject();
            await _constraintRepository.UpdateAsync(constraint, autoSave: true);
            return ToDto(constraint);
        }

        [Authorize(SmartConcretePermissions.Orders.Edit)]
        public async Task<OrderConstraintDto> Resolve(Guid id)
        {
            var constraint = await _constraintRepository.GetAsync(id);
            var order = constraint.OrderId == null ? null : await _orderRepository.FindAsync(constraint.OrderId.Value);
            constraint.Resolve(order);
            if (order != null)
                await _orderRepository.UpdateAsync(order);
            await _constraintRepository.UpdateAsync(constraint, autoSave: true);
            await _hubContext.Clients.All.SendAsync("DatabaseUpdated");
            return ToDto(constraint);
        }

        private static DateTime? ParseDate(string? value, string format) =>
            DateTime.TryParseExact(value, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;

        private static OrderConstraintDto ToDto(OrderConstraint c) => new()
        {
            Id = c.Id,
            OrderId = c.OrderId,
            OrderCode = c.OrderCode,
            ClientName = c.OrderFk?.ClientListsFk?.NumeClient,
            OrderDate = c.OrderFk?.Date,
            OrderTime = c.OrderFk?.Time,
            OrderVolume = c.OrderFk?.RequestVolume,
            Type = c.Type,
            State = c.State,
            Description = c.Description,
            SourceMessage = c.SourceMessage,
            ReceivedAt = c.ReceivedAt,
            ProposedDate = c.ProposedDate,
            ProposedTime = c.ProposedTime,
            ProposedVolume = c.ProposedVolume,
            Evidence = c.Evidence,
            ResolvesConstraintId = c.ResolvesConstraintId,
            LastResponsibleMoment = c.LastResponsibleMoment,
            Warnings = string.IsNullOrEmpty(c.Warnings) ? new() : c.Warnings.Split('\n').ToList(),
            Mode = c.Mode,
            CreationTime = c.CreationTime,
        };

        // Contractul JSON cu serviciul Python (python/agents/schemas.py), în snake_case.
        private record AgentOrder(string OrderCode, string Client, string Date, string? Time, decimal Volume, string Product, string Address);
        private record AgentActiveConstraint(string Id, string OrderCode, string Type, string Description);
        private record AgentRequest(string Message, string ReceivedAt, List<AgentOrder> Orders, List<AgentActiveConstraint> ActiveConstraints, bool DraftReply);
        private record AgentUsage(int LlmCalls, int InputTokens, int OutputTokens);
        private record AgentProposal(string Type, string? OrderCode, bool OrderFound, string? NewDate, string? NewTime, decimal? NewVolume,
            string? Description, string? Evidence, string? ResolvesConstraintId, string? LastResponsibleMoment, List<string> Warnings);
        private record AgentResponse(string Mode, List<AgentProposal> Proposals, string? ReplyDraft, AgentUsage Usage, int LatencyMs);
    }
}
