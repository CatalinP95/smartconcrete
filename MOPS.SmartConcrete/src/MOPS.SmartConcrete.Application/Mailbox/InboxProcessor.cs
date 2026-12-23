using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MOPS.SmartConcrete.Agents;
using MOPS.SmartConcrete.OrderConstraints;
using MOPS.SmartConcrete.Orders;
using MOPS.SmartConcrete.Supply;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace MOPS.SmartConcrete.Mailbox
{
    // procesarea unui mesaj sosit: expeditor -> agenți -> aplică / negociază / escaladează -> răspuns
    public class InboxProcessor : ITransientDependency
    {
        private static readonly Dictionary<string, string> TypeLabels = new()
        {
            [OrderConstraintTypes.Postpone] = "Amânare",
            [OrderConstraintTypes.VolumeChange] = "Volum",
            [OrderConstraintTypes.Cancel] = "Anulare",
            [OrderConstraintTypes.Restriction] = "Restricție",
            [OrderConstraintTypes.Confirmation] = "Confirmare",
            [OrderConstraintTypes.Risk] = "Risc",
        };

        private readonly IRepository<InboundMessage, Guid> _inboundRepository;
        private readonly IRepository<OutboundMessage, Guid> _outboundRepository;
        private readonly IRepository<OrderConstraint, Guid> _constraintRepository;
        private readonly IRepository<Order, Guid> _orderRepository;
        private readonly IRepository<MaterialStock, Guid> _stockRepository;
        private readonly AgentAnalysisService _analysis;
        private readonly SupplyReplyHandler _supplyReplies;
        private readonly SupplyPlanner _supplyPlanner;
        private readonly OutboundMailer _mailer;
        private readonly IUnitOfWorkManager _unitOfWorkManager;
        private readonly IConfiguration _configuration;
        private readonly IClock _clock;
        private readonly IHubContext<OrdersHub> _hubContext;
        private readonly MailboxRuntimeStatus _status;
        private readonly ILogger<InboxProcessor> _logger;

        public InboxProcessor(
            IRepository<InboundMessage, Guid> inboundRepository,
            IRepository<OutboundMessage, Guid> outboundRepository,
            IRepository<OrderConstraint, Guid> constraintRepository,
            IRepository<Order, Guid> orderRepository,
            IRepository<MaterialStock, Guid> stockRepository,
            AgentAnalysisService analysis,
            SupplyReplyHandler supplyReplies,
            SupplyPlanner supplyPlanner,
            OutboundMailer mailer,
            IUnitOfWorkManager unitOfWorkManager,
            IConfiguration configuration,
            IClock clock,
            IHubContext<OrdersHub> hubContext,
            MailboxRuntimeStatus status,
            ILogger<InboxProcessor> logger)
        {
            _inboundRepository = inboundRepository;
            _outboundRepository = outboundRepository;
            _constraintRepository = constraintRepository;
            _orderRepository = orderRepository;
            _stockRepository = stockRepository;
            _analysis = analysis;
            _supplyReplies = supplyReplies;
            _supplyPlanner = supplyPlanner;
            _mailer = mailer;
            _unitOfWorkManager = unitOfWorkManager;
            _configuration = configuration;
            _clock = clock;
            _hubContext = hubContext;
            _status = status;
            _logger = logger;
        }

        public int MaxAttempts => _configuration.GetValue("Mailbox:MaxAttempts", 3);
        public bool AutonomyEnabled => _configuration.GetValue("Mailbox:Autonomy", true);
        // după o modificare aplicată, recalculăm aprovizionarea
        public bool ReplanSupplyOnChange => _configuration.GetValue("Supply:ReplanOnChange", true);

        public async Task<int> ProcessPendingAsync(CancellationToken cancellationToken = default)
        {
            List<Guid> ids;
            using (var uow = _unitOfWorkManager.Begin(requiresNew: true))
            {
                var pending = await _inboundRepository.GetListAsync(m => m.State == InboundMessageStates.New, cancellationToken: cancellationToken);
                ids = pending.OrderBy(m => m.ReceivedAt).ThenBy(m => m.CreationTime).Take(5).Select(m => m.Id).ToList();
                await uow.CompleteAsync(cancellationToken);
            }

            foreach (var id in ids)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await ProcessOneAsync(id, cancellationToken);
            }

            _status.LastRunAt = _clock.Now;
            return ids.Count;
        }

        public async Task ProcessOneAsync(Guid id, CancellationToken cancellationToken = default)
        {
            using (var uow = _unitOfWorkManager.Begin(requiresNew: true))
            {
                var message = await _inboundRepository.GetAsync(id, cancellationToken: cancellationToken);
                if (!message.CanBeProcessed)
                    return;
                message.MarkProcessing();
                await _inboundRepository.UpdateAsync(message, autoSave: true, cancellationToken);
                await uow.CompleteAsync(cancellationToken);
            }

            try
            {
                var replanSupply = false;
                var ordersChanged = false;
                // tranzacțional, ca să nu rămână propuneri orfane dacă pică la mijloc
                using (var uow = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true))
                {
                    var message = await _inboundRepository.GetAsync(id, cancellationToken: cancellationToken);

                    // furnizor? -> agentul de aprovizionare
                    var stocks = await _stockRepository.GetListAsync(cancellationToken: cancellationToken);
                    var supplier = SupplierResolver.Resolve(message.FromAddress, message.FromName, stocks);
                    if (supplier != null)
                    {
                        replanSupply = await _supplyReplies.HandleAsync(message, supplier, cancellationToken);
                        await _inboundRepository.UpdateAsync(message, autoSave: true, cancellationToken);
                        await uow.CompleteAsync(cancellationToken);
                    }
                    else
                    {
                        var outcome = await ProcessClientMessageAsync(message, cancellationToken);
                        await _inboundRepository.UpdateAsync(message, autoSave: true, cancellationToken);
                        await uow.CompleteAsync(cancellationToken);
                        if (outcome == null)
                        {
                            await NotifyAsync(false);
                            return;
                        }
                        ordersChanged = outcome.Value > 0;
                        replanSupply = ordersChanged && ReplanSupplyOnChange;
                    }
                }

                _status.LastProcessedAt = _clock.Now;
                _status.ProcessedTotal++;
                _status.LastError = null;
                await NotifyAsync(ordersChanged);
                if (replanSupply)
                    await _supplyPlanner.RunAsync(ordersChanged ? "modificare aplicată automat" : "răspuns furnizor", cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Procesarea mesajului {MessageId} a eșuat", id);
                using var uow = _unitOfWorkManager.Begin(requiresNew: true);
                var message = await _inboundRepository.GetAsync(id, cancellationToken: cancellationToken);
                message.MarkFailed(ex.Message, MaxAttempts);
                await _inboundRepository.UpdateAsync(message, autoSave: true, cancellationToken);
                await uow.CompleteAsync(cancellationToken);
                _status.LastError = ex.Message;
                await NotifyAsync(false);
            }
        }

        // întoarce câte modificări s-au aplicat automat; null = analiza a eșuat (se reia)
        private async Task<int?> ProcessClientMessageAsync(InboundMessage message, CancellationToken cancellationToken)
        {
            // 1. expeditorul
            var orders = await _analysis.GetOpenOrdersAsync(message.ReceivedAt);
            var sender = SenderResolver.Resolve(message.FromAddress, message.FromName, message.Subject, message.Body, orders);
            message.Kind = InboundKinds.Client;
            message.ClientId = sender.ClientId;
            message.ClientName = sender.ClientName;
            message.SenderResolution = sender.How;

            // 2. agenții
            var result = await _analysis.AnalyzeAsync(new AgentAnalysisContext
            {
                Message = message.Body,
                ReceivedAt = message.ReceivedAt,
                Channel = message.Channel,
                Subject = message.Subject,
                Sender = new AgentSender(message.FromAddress, message.FromName, sender.ClientName, sender.OrderCodes),
                Autonomy = AutonomyEnabled,
                Fallback = true,
                InboundMessageId = message.Id,
                Orders = orders,
            });

            if (!result.Success)
            {
                message.MarkFailed(result.Error ?? "Analiza a eșuat.", MaxAttempts);
                _status.LastError = result.Error;
                return null;
            }

            // 3. auto se aplică, negotiate intră în negociere, restul rămâne Propusa
            int autoApplied = 0, escalated = 0, negotiated = 0;
            foreach (var constraint in result.Constraints)
            {
                if (AutonomyEnabled && constraint.Decision == OrderConstraintDecisions.Negotiate && constraint.OrderId != null)
                {
                    constraint.State = OrderConstraintStates.Negotiating;
                    await _constraintRepository.UpdateAsync(constraint, cancellationToken: cancellationToken);
                    negotiated++;
                    continue;
                }

                var safe = AutonomyEnabled
                           && constraint.Decision == OrderConstraintDecisions.Auto
                           && constraint.OrderId != null
                           && constraint.Type != OrderConstraintTypes.Cancel;
                if (!safe)
                {
                    escalated++;
                    continue;
                }

                var order = orders.FirstOrDefault(o => o.Id == constraint.OrderId)
                            ?? await _orderRepository.GetAsync(constraint.OrderId!.Value, cancellationToken: cancellationToken);
                constraint.ApplyTo(order, null);
                constraint.AppliedBy = OrderConstraintAppliers.Agent;
                await CloseResolvedAsync(constraint, order, cancellationToken);
                await _orderRepository.UpdateAsync(order, cancellationToken: cancellationToken);
                await _constraintRepository.UpdateAsync(constraint, cancellationToken: cancellationToken);
                autoApplied++;
            }

            message.Mode = result.Mode;
            message.FallbackReason = result.FallbackReason;
            message.LlmCalls = result.LlmCalls;
            message.InputTokens = result.InputTokens;
            message.OutputTokens = result.OutputTokens;
            message.LatencyMs = result.LatencyMs;
            message.TraceJson = JsonSerializer.Serialize(result.Trace);
            message.Summary = BuildSummary(result.Constraints);
            message.MarkDone(result.Constraints.Count, autoApplied, escalated, _clock.Now, negotiated);

            // fără LLM nu ne bazăm pe „nicio constrângere”: verifică un om
            var unanalyzed = result.Mode == "regex_fallback" && result.Constraints.Count == 0 && sender.ClientId != null;
            if (unanalyzed)
            {
                message.State = InboundMessageStates.Escalated;
                message.Summary = "LLM indisponibil: regulile nu au găsit nicio modificare; de verificat manual.";
            }

            // 4. răspunsul către client + alerta pentru dispecer
            if (!string.IsNullOrWhiteSpace(result.ReplyDraft) && message.Channel != InboundChannels.Manual)
            {
                var reply = new OutboundMessage
                {
                    InReplyToId = message.Id,
                    Kind = OutboundMessageKinds.ClientReply,
                    ToAddress = message.FromAddress,
                    ToName = message.FromName ?? sender.ClientName,
                    Subject = ReplySubject(message.Subject),
                    Body = result.ReplyDraft.Trim() + "\n\n" + OutboundMailer.Signature,
                    SentAt = _clock.Now,
                };
                await _mailer.SendAsync(reply, message.ExternalId);
                await _outboundRepository.InsertAsync(reply, autoSave: true, cancellationToken);
                message.ReplyId = reply.Id;
            }

            if ((escalated > 0 || unanalyzed) && !string.IsNullOrWhiteSpace(_mailer.DispatcherEmail))
            {
                var alert = new OutboundMessage
                {
                    InReplyToId = message.Id,
                    Kind = OutboundMessageKinds.DispatcherAlert,
                    ToAddress = _mailer.DispatcherEmail,
                    ToName = "Dispecerat",
                    Subject = unanalyzed
                        ? $"[SmartConcrete] Mesaj neanalizat (LLM indisponibil): {message.FromName ?? message.FromAddress}"
                        : $"[SmartConcrete] {escalated} modificări așteaptă decizia: {message.FromName ?? message.FromAddress}",
                    Body = BuildAlert(message, result.Constraints, unanalyzed ? message.Summary : null),
                    SentAt = _clock.Now,
                };
                await _mailer.SendAsync(alert);
                await _outboundRepository.InsertAsync(alert, autoSave: true, cancellationToken);
            }

            return autoApplied;
        }

        // confirmarea închide restricția; amânarea acceptată închide negocierea (și celelalte de pe aceeași comandă)
        private async Task CloseResolvedAsync(OrderConstraint constraint, Order order, CancellationToken cancellationToken)
        {
            if (constraint.ResolvesConstraintId != null)
            {
                var resolved = await _constraintRepository.FindAsync(constraint.ResolvesConstraintId.Value, cancellationToken: cancellationToken);
                if (resolved?.State == OrderConstraintStates.Active)
                {
                    resolved.Resolve(order);
                    await _constraintRepository.UpdateAsync(resolved, cancellationToken: cancellationToken);
                }
                else if (resolved?.State == OrderConstraintStates.Negotiating)
                {
                    resolved.CloseNegotiation(true);
                    await _constraintRepository.UpdateAsync(resolved, cancellationToken: cancellationToken);
                }
            }
            if (constraint.Type == OrderConstraintTypes.Postpone)
            {
                var others = await _constraintRepository.GetListAsync(c =>
                    c.OrderId == order.Id && c.State == OrderConstraintStates.Negotiating && c.Id != constraint.Id, cancellationToken: cancellationToken);
                foreach (var neg in others.Where(n => n.State == OrderConstraintStates.Negotiating))
                {
                    neg.CloseNegotiation(true);
                    await _constraintRepository.UpdateAsync(neg, cancellationToken: cancellationToken);
                }
            }
        }

        private async Task NotifyAsync(bool ordersChanged)
        {
            try
            {
                await _hubContext.Clients.All.SendAsync("InboxUpdated");
                if (ordersChanged)
                    await _hubContext.Clients.All.SendAsync("DatabaseUpdated");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Notificarea SignalR a eșuat");
            }
        }

        private static string ReplySubject(string? subject)
        {
            if (string.IsNullOrWhiteSpace(subject))
                return "Programarea livrării de beton";
            return subject.StartsWith("Re:", StringComparison.OrdinalIgnoreCase) ? subject : "Re: " + subject;
        }

        private static string BuildSummary(IReadOnlyCollection<OrderConstraint> constraints)
        {
            if (constraints.Count == 0)
                return "Nu afectează nicio comandă.";
            return string.Join("; ", constraints.Select(c =>
            {
                var label = TypeLabels.GetValueOrDefault(c.Type, c.Type);
                var what = c.Type switch
                {
                    OrderConstraintTypes.Postpone => $"{c.ProposedDate:dd.MM} {c.ProposedTime}".Trim(),
                    OrderConstraintTypes.VolumeChange => $"{c.ProposedVolume} mc",
                    _ => "",
                };
                var outcome = c.State == OrderConstraintStates.Negotiating ? "în negociere cu clientul"
                    : c.AppliedBy == OrderConstraintAppliers.Agent ? "aplicată automat"
                    : "așteaptă dispecerul";
                return $"{label} {c.OrderCode ?? "?"} {what}".Trim() + $" ({outcome})";
            }));
        }

        private static string BuildAlert(InboundMessage message, IReadOnlyCollection<OrderConstraint> constraints, string? note = null)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Mesaj de la {message.FromName ?? "?"} <{message.FromAddress}> primit la {message.ReceivedAt:dd.MM.yyyy HH:mm}.");
            sb.AppendLine();
            if (note != null)
            {
                sb.AppendLine(note);
                sb.AppendLine();
                sb.AppendLine("Textul mesajului:");
                sb.AppendLine(message.Body.Trim());
                sb.AppendLine();
            }
            foreach (var c in constraints.Where(c => c.AppliedBy != OrderConstraintAppliers.Agent && c.State != OrderConstraintStates.Negotiating))
            {
                sb.AppendLine($"- {TypeLabels.GetValueOrDefault(c.Type, c.Type)} pe {c.OrderCode ?? "comandă neidentificată"}: {c.Description}");
                if (!string.IsNullOrWhiteSpace(c.CapacityNote))
                    sb.AppendLine($"    plan: {c.CapacityNote}");
                foreach (var reason in (c.DecisionReasons ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries))
                    sb.AppendLine($"    motiv: {reason}");
            }
            sb.AppendLine();
            sb.AppendLine("Deschideți „Centru de coordonare” în SmartConcrete pentru a aproba sau respinge.");
            return sb.ToString();
        }
    }
}
