using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using MOPS.SmartConcrete.Agents;
using MOPS.SmartConcrete.Mailbox;
using MOPS.SmartConcrete.OrderConstraints;
using MOPS.SmartConcrete.Orders;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace MOPS.SmartConcrete.Events
{
    // evaluează un eveniment extern peste comenzi și face propuneri pentru dispecer (nimic automat)
    public class EventProcessor : ITransientDependency
    {
        private readonly IRepository<ExternalEvent, Guid> _eventRepository;
        private readonly IRepository<OrderConstraint, Guid> _constraintRepository;
        private readonly IRepository<OutboundMessage, Guid> _outboundRepository;
        private readonly AgentAnalysisService _analysis;
        private readonly PlanningAgentClient _client;
        private readonly OutboundMailer _mailer;
        private readonly IUnitOfWorkManager _unitOfWorkManager;
        private readonly IHubContext<OrdersHub> _hubContext;
        private readonly IClock _clock;
        private readonly ILogger<EventProcessor> _logger;

        public EventProcessor(IRepository<ExternalEvent, Guid> eventRepository, IRepository<OrderConstraint, Guid> constraintRepository,
            IRepository<OutboundMessage, Guid> outboundRepository, AgentAnalysisService analysis, PlanningAgentClient client,
            OutboundMailer mailer, IUnitOfWorkManager unitOfWorkManager, IHubContext<OrdersHub> hubContext, IClock clock,
            ILogger<EventProcessor> logger)
        {
            _eventRepository = eventRepository;
            _constraintRepository = constraintRepository;
            _outboundRepository = outboundRepository;
            _analysis = analysis;
            _client = client;
            _mailer = mailer;
            _unitOfWorkManager = unitOfWorkManager;
            _hubContext = hubContext;
            _clock = clock;
            _logger = logger;
        }

        public async Task AssessAsync(Guid eventId, CancellationToken cancellationToken = default)
        {
            try
            {
                // același UoW cu app service-ul (evenimentul nu e încă salvat)
                using var uow = _unitOfWorkManager.Begin(requiresNew: false);
                var ev = await _eventRepository.GetAsync(eventId, cancellationToken: cancellationToken);
                var orders = await _analysis.GetOpenOrdersAsync(ev.StartsAt);
                var capacity = await _analysis.GetCapacityJsonAsync() ?? CapacityProvider.ToJson(new Planning.Dtos.CapacitySettingsDto());
                var call = await _client.AssessEventAsync(new EventAssessRequestJson(
                    new ExternalEventJson(ev.Kind, ev.Title, ev.Description ?? "", Iso(ev.StartsAt), Iso(ev.EndsAt), ev.Station, ev.Severity),
                    Iso(ev.ReceivedAt), await _analysis.BuildAgentOrdersAsync(orders), capacity, true));
                if (!call.Success || call.Value == null)
                {
                    ev.State = ExternalEventStates.Failed;
                    ev.Error = call.Error;
                    await _eventRepository.UpdateAsync(ev, autoSave: true, cancellationToken);
                    await uow.CompleteAsync(cancellationToken);
                    await NotifyAsync();
                    return;
                }

                var result = call.Value;
                ev.Mode = result.Mode;
                ev.FallbackReason = result.FallbackReason;
                ev.LlmCalls = result.Usage.LlmCalls;
                ev.ImpactsJson = JsonSerializer.Serialize(result.Impacts, AgentAnalysisService.SnakeCase);
                ev.TraceJson = JsonSerializer.Serialize(AgentAnalysisService.ToTrace(result.Trace));
                ev.ClientNoticeDraft = result.ClientNoticeDraft;
                ev.AffectedCount = result.Impacts.Count;
                ev.AssessedAt = _clock.Now;
                ev.State = ExternalEventStates.Assessed;
                ev.Error = null;

                var ordersByCode = orders.Where(o => o.OrderCode != null).GroupBy(o => o.OrderCode).ToDictionary(g => g.Key, g => g.First());
                foreach (var impact in result.Impacts)
                {
                    var order = ordersByCode.GetValueOrDefault(impact.OrderCode);
                    var move = impact.Recommendation == "muta" && impact.SuggestedSlot != null;
                    var constraint = new OrderConstraint
                    {
                        OrderId = order?.Id,
                        OrderFk = order,
                        OrderCode = impact.OrderCode,
                        Type = move ? OrderConstraintTypes.Postpone : OrderConstraintTypes.Risk,
                        State = OrderConstraintStates.Proposed,
                        Description = move
                            ? $"Mutare propusă din cauza „{ev.Title}”: {impact.SuggestedSlot!.Date} {impact.SuggestedSlot.Time}" + (string.IsNullOrEmpty(impact.SuggestedSlot.Note) ? "" : $" {impact.SuggestedSlot.Note}")
                            : $"Risc: {impact.Risk} ({impact.Recommendation})",
                        SourceMessage = $"{ev.Title}: {ev.Description}".Trim(' ', ':'),
                        ReceivedAt = ev.ReceivedAt,
                        ProposedDate = impact.SuggestedSlot == null ? null : AgentAnalysisService.ParseDate(impact.SuggestedSlot.Date, "yyyy-MM-dd"),
                        ProposedTime = impact.SuggestedSlot?.Time,
                        Evidence = impact.Reason,
                        Mode = result.Mode,
                        Decision = OrderConstraintDecisions.Escalate,
                        DecisionReasons = "Propunere proactivă după un eveniment extern; dispecerul confirmă înainte de orice schimbare.",
                        ExternalEventId = ev.Id,
                        CapacityNote = impact.SuggestedSlot == null ? null : $"Interval liber găsit de planificator: {impact.SuggestedSlot.Date} {impact.SuggestedSlot.Time} {impact.SuggestedSlot.Note}".Trim(),
                    };
                    await _constraintRepository.InsertAsync(constraint, autoSave: true, cancellationToken);
                }

                if (result.Impacts.Count > 0 && !string.IsNullOrWhiteSpace(_mailer.DispatcherEmail))
                {
                    var sb = new StringBuilder();
                    sb.AppendLine($"Eveniment extern: {ev.Title} ({ev.StartsAt:dd.MM HH:mm}–{ev.EndsAt:dd.MM HH:mm}){(string.IsNullOrEmpty(ev.Station) ? "" : $", stația {ev.Station}")}.");
                    sb.AppendLine();
                    foreach (var i in result.Impacts)
                        sb.AppendLine($"- {i.OrderCode} ({i.Client}) {i.Date} {i.Time}: {i.Recommendation} — {i.Reason}");
                    sb.AppendLine();
                    sb.AppendLine("Propunerile așteaptă în „Centru de coordonare” / „Plan și aprovizionare”; înștiințarea clienților pleacă doar la cererea dumneavoastră.");
                    var alert = new OutboundMessage
                    {
                        Kind = OutboundMessageKinds.DispatcherAlert,
                        ToAddress = _mailer.DispatcherEmail,
                        ToName = "Dispecerat",
                        Subject = $"[SmartConcrete] {ev.Title}: {result.Impacts.Count} livrări afectate",
                        Body = sb.ToString(),
                        SentAt = _clock.Now,
                    };
                    await _mailer.SendAsync(alert);
                    await _outboundRepository.InsertAsync(alert, autoSave: true, cancellationToken);
                }

                await _eventRepository.UpdateAsync(ev, autoSave: true, cancellationToken);
                await uow.CompleteAsync(cancellationToken);
                await NotifyAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Evaluarea evenimentului {EventId} a eșuat", eventId);
                using var uow = _unitOfWorkManager.Begin(requiresNew: false);
                var ev = await _eventRepository.FindAsync(eventId, cancellationToken: cancellationToken);
                if (ev != null)
                {
                    ev.State = ExternalEventStates.Failed;
                    ev.Error = ex.Message;
                    await _eventRepository.UpdateAsync(ev, autoSave: true, cancellationToken);
                }
                await uow.CompleteAsync(cancellationToken);
            }
        }

        public async Task NotifyAsync()
        {
            try
            {
                await _hubContext.Clients.All.SendAsync("EventsUpdated");
                await _hubContext.Clients.All.SendAsync("InboxUpdated");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Notificarea SignalR a eșuat");
            }
        }

        private static string Iso(DateTime d) => d.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture);
    }
}
