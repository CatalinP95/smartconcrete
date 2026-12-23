using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Configuration;
using MOPS.SmartConcrete.Agents;
using MOPS.SmartConcrete.Mailbox.Dtos;
using MOPS.SmartConcrete.OrderConstraints;
using MOPS.SmartConcrete.Orders;
using MOPS.SmartConcrete.Permissions;
using MOPS.SmartConcrete.Supply;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Repositories;

namespace MOPS.SmartConcrete.Mailbox
{
    [Authorize(SmartConcretePermissions.Orders.Default)]
    public class MailboxAppService : ApplicationService, IMailboxAppService
    {
        private readonly IRepository<InboundMessage, Guid> _inboundRepository;
        private readonly IRepository<OutboundMessage, Guid> _outboundRepository;
        private readonly IRepository<OrderConstraint, Guid> _constraintRepository;
        private readonly IRepository<SupplyOrder, Guid> _supplyRepository;
        private readonly AgentAnalysisService _analysis;
        private readonly MailboxRuntimeStatus _status;
        private readonly IConfiguration _configuration;
        private readonly IHubContext<OrdersHub> _hubContext;

        public MailboxAppService(
            IRepository<InboundMessage, Guid> inboundRepository,
            IRepository<OutboundMessage, Guid> outboundRepository,
            IRepository<OrderConstraint, Guid> constraintRepository,
            IRepository<SupplyOrder, Guid> supplyRepository,
            AgentAnalysisService analysis,
            MailboxRuntimeStatus status,
            IConfiguration configuration,
            IHubContext<OrdersHub> hubContext)
        {
            _inboundRepository = inboundRepository;
            _outboundRepository = outboundRepository;
            _constraintRepository = constraintRepository;
            _supplyRepository = supplyRepository;
            _analysis = analysis;
            _status = status;
            _configuration = configuration;
            _hubContext = hubContext;
        }

        public async Task<List<InboundMessageDto>> GetInbound(GetInboundInput input)
        {
            var query = await _inboundRepository.GetQueryableAsync();
            if (!string.IsNullOrWhiteSpace(input.StateFilter))
                query = query.Where(m => m.State == input.StateFilter);
            var take = Math.Clamp(input.MaxResultCount, 1, 500);
            var list = await AsyncExecuter.ToListAsync(query.OrderByDescending(m => m.ReceivedAt).ThenByDescending(m => m.CreationTime).Take(take));
            return list.Select(ToDto).ToList();
        }

        public async Task<InboundMessageDetailDto> Get(Guid id)
        {
            var message = await _inboundRepository.GetAsync(id);
            var dto = new InboundMessageDetailDto();
            Copy(message, dto);

            var constraints = await _constraintRepository.WithDetailsAsync(x => x.OrderFk, x => x.OrderFk.ClientListsFk);
            var list = await AsyncExecuter.ToListAsync(constraints.Where(c => c.InboundMessageId == id).OrderBy(c => c.CreationTime));
            dto.Constraints = list.Select(OrderConstraintDtoMapper.ToDto).ToList();

            if (!string.IsNullOrWhiteSpace(message.TraceJson))
            {
                try { dto.Trace = JsonSerializer.Deserialize<List<TraceStepDto>>(message.TraceJson) ?? new(); }
                catch (JsonException) { dto.Trace = new(); }
            }
            if (message.ReplyId != null)
            {
                var reply = await _outboundRepository.FindAsync(message.ReplyId.Value);
                dto.Reply = reply == null ? null : ToDto(reply);
            }
            return dto;
        }

        public async Task<List<OutboundMessageDto>> GetOutbound()
        {
            var query = await _outboundRepository.GetQueryableAsync();
            var list = await AsyncExecuter.ToListAsync(query.OrderByDescending(m => m.SentAt).Take(100));
            return list.Select(ToDto).ToList();
        }

        // aici livrează serverul SMTP mock (mailserver.py)
        [AllowAnonymous]
        public async Task<InboundMessageDto> Receive(ReceiveMessageInput input)
        {
            var expected = _configuration["Mailbox:InboundApiKey"];
            if (string.IsNullOrWhiteSpace(expected) || !string.Equals(expected, input.ApiKey, StringComparison.Ordinal))
                throw new AbpAuthorizationException("Cheia API pentru mesajele primite lipsește sau este greșită (Mailbox:InboundApiKey).");
            if (string.IsNullOrWhiteSpace(input.Body))
                throw new UserFriendlyException("Mesajul este gol.");

            if (!string.IsNullOrWhiteSpace(input.ExternalId))
            {
                var existing = await _inboundRepository.FirstOrDefaultAsync(m => m.ExternalId == input.ExternalId);
                if (existing != null)
                    return ToDto(existing);
            }

            var message = await InsertAsync(input.Channel ?? InboundChannels.Email, input.FromName, input.FromAddress,
                input.ToAddress ?? _configuration["Mailbox:PlantAddress"], input.Subject, input.Body, input.ReceivedAt ?? Clock.Now, input.ExternalId);
            return ToDto(message);
        }

        [Authorize(SmartConcretePermissions.Orders.Edit)]
        public async Task<InboundMessageDto> Simulate(SimulateScenarioInput input)
        {
            var now = Clock.Now;
            var orders = await _analysis.GetOpenOrdersAsync(now);
            var active = await _analysis.GetActiveConstraintsAsync(orders);
            var sent = await _supplyRepository.GetListAsync(s => s.State == SupplyOrderStates.Sent || s.State == SupplyOrderStates.Confirmed || s.State == SupplyOrderStates.Delayed);
            var draft = ScenarioCatalog.Build(input.Scenario, orders, active, sent);
            var message = await InsertAsync(InboundChannels.Simulator, draft.FromName, draft.FromAddress,
                _configuration["Mailbox:PlantAddress"], draft.Subject, draft.Body, now, null);
            return ToDto(message);
        }

        [Authorize(SmartConcretePermissions.Orders.Edit)]
        public async Task<InboundMessageDto> Reprocess(Guid id)
        {
            var message = await _inboundRepository.GetAsync(id);
            if (message.State == InboundMessageStates.Processing)
                throw new UserFriendlyException("Mesajul este deja în lucru.");
            message.State = InboundMessageStates.New;
            message.Error = null;
            message.Attempts = 0;
            await _inboundRepository.UpdateAsync(message, autoSave: true);
            await _hubContext.Clients.All.SendAsync("InboxUpdated");
            return ToDto(message);
        }

        public async Task<MailboxStatusDto> GetStatus()
        {
            var health = await _analysis.GetHealthAsync();
            var smtp = _configuration.GetSection("Mailbox:Smtp");
            var dto = new MailboxStatusDto
            {
                WorkerEnabled = _configuration.GetValue("Mailbox:WorkerEnabled", true),
                Autonomy = _configuration.GetValue("Mailbox:Autonomy", true),
                PollSeconds = _configuration.GetValue("Mailbox:PollSeconds", 5),
                LastRunAt = _status.LastRunAt,
                LastProcessedAt = _status.LastProcessedAt,
                LastError = _status.LastError,
                ProcessedTotal = _status.ProcessedTotal,
                AgentServiceUrl = _analysis.ServiceUrl,
                AgentServiceOnline = health != null,
                AgentServiceModel = health?.Model,
                AgentServiceHasKey = health?.ApiKeySet,
                PlantAddress = _configuration["Mailbox:PlantAddress"] ?? "dispecerat@smartconcrete.local",
                SmtpEnabled = smtp.GetValue("Enabled", false),
                SmtpTarget = smtp.GetValue("Enabled", false) ? $"{smtp["Host"] ?? "localhost"}:{smtp.GetValue("Port", 1025)}" : null,
                Scenarios = ScenarioCatalog.All,
            };
            foreach (var state in new[] { InboundMessageStates.New, InboundMessageStates.Processing, InboundMessageStates.Processed,
                         InboundMessageStates.Escalated, InboundMessageStates.Negotiating, InboundMessageStates.Irrelevant, InboundMessageStates.Failed })
            {
                dto.Counts[state] = (int)await _inboundRepository.CountAsync(m => m.State == state);
            }
            return dto;
        }

        private async Task<InboundMessage> InsertAsync(string channel, string? fromName, string? fromAddress, string? toAddress,
            string? subject, string body, DateTime receivedAt, string? externalId)
        {
            var message = new InboundMessage
            {
                Channel = channel,
                FromName = fromName,
                FromAddress = fromAddress,
                ToAddress = toAddress,
                Subject = subject,
                Body = body,
                ReceivedAt = receivedAt,
                ExternalId = externalId,
                State = InboundMessageStates.New,
            };
            await _inboundRepository.InsertAsync(message, autoSave: true);
            await _hubContext.Clients.All.SendAsync("InboxUpdated");
            return message;
        }

        private static InboundMessageDto ToDto(InboundMessage m)
        {
            var dto = new InboundMessageDto();
            Copy(m, dto);
            return dto;
        }

        private static void Copy(InboundMessage m, InboundMessageDto dto)
        {
            dto.Id = m.Id;
            dto.Channel = m.Channel;
            dto.FromAddress = m.FromAddress;
            dto.FromName = m.FromName;
            dto.ToAddress = m.ToAddress;
            dto.Subject = m.Subject;
            dto.Body = m.Body;
            dto.ReceivedAt = m.ReceivedAt;
            dto.State = m.State;
            dto.Attempts = m.Attempts;
            dto.ProcessedAt = m.ProcessedAt;
            dto.Error = m.Error;
            dto.ClientId = m.ClientId;
            dto.ClientName = m.ClientName;
            dto.SenderResolution = m.SenderResolution;
            dto.Mode = m.Mode;
            dto.FallbackReason = m.FallbackReason;
            dto.LlmCalls = m.LlmCalls;
            dto.InputTokens = m.InputTokens;
            dto.OutputTokens = m.OutputTokens;
            dto.LatencyMs = m.LatencyMs;
            dto.ProposalsCount = m.ProposalsCount;
            dto.AutoAppliedCount = m.AutoAppliedCount;
            dto.EscalatedCount = m.EscalatedCount;
            dto.NegotiatedCount = m.NegotiatedCount;
            dto.Kind = m.Kind;
            dto.Summary = m.Summary;
            dto.ReplyId = m.ReplyId;
            dto.CreationTime = m.CreationTime;
        }

        private static OutboundMessageDto ToDto(OutboundMessage m) => new()
        {
            Id = m.Id,
            InReplyToId = m.InReplyToId,
            Kind = m.Kind,
            ToAddress = m.ToAddress,
            ToName = m.ToName,
            Subject = m.Subject,
            Body = m.Body,
            State = m.State,
            SentAt = m.SentAt,
            Error = m.Error,
        };
    }
}
