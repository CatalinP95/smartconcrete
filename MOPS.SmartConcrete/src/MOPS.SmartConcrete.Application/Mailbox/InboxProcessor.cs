using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Mail;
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
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace MOPS.SmartConcrete.Mailbox
{
    // Procesează un mesaj sosit: identifică expeditorul, rulează agenții, aplică singur modificările
    // marcate „auto” de politica de autonomie, escaladează restul și trimite răspunsul clientului.
    public class InboxProcessor : ITransientDependency
    {
        private const string Signature = "Dispeceratul stației de betoane SmartConcrete\n(mesaj generat de sistemul de agenți; un dispecer verifică modificările escaladate)";

        private static readonly Dictionary<string, string> TypeLabels = new()
        {
            [OrderConstraintTypes.Postpone] = "Amânare",
            [OrderConstraintTypes.VolumeChange] = "Volum",
            [OrderConstraintTypes.Cancel] = "Anulare",
            [OrderConstraintTypes.Restriction] = "Restricție",
            [OrderConstraintTypes.Confirmation] = "Confirmare",
        };

        private readonly IRepository<InboundMessage, Guid> _inboundRepository;
        private readonly IRepository<OutboundMessage, Guid> _outboundRepository;
        private readonly IRepository<OrderConstraint, Guid> _constraintRepository;
        private readonly IRepository<Order, Guid> _orderRepository;
        private readonly AgentAnalysisService _analysis;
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
            AgentAnalysisService analysis,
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
            _analysis = analysis;
            _unitOfWorkManager = unitOfWorkManager;
            _configuration = configuration;
            _clock = clock;
            _hubContext = hubContext;
            _status = status;
            _logger = logger;
        }

        public int MaxAttempts => _configuration.GetValue("Mailbox:MaxAttempts", 3);
        public bool AutonomyEnabled => _configuration.GetValue("Mailbox:Autonomy", true);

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
                using var uow = _unitOfWorkManager.Begin(requiresNew: true);
                var message = await _inboundRepository.GetAsync(id, cancellationToken: cancellationToken);

                // 1. Cine scrie? Doar clienții cu comenzi deschise sunt candidați.
                var orders = await _analysis.GetOpenOrdersAsync(message.ReceivedAt);
                var sender = SenderResolver.Resolve(message.FromAddress, message.FromName, message.Subject, message.Body, orders);
                message.ClientId = sender.ClientId;
                message.ClientName = sender.ClientName;
                message.SenderResolution = sender.How;

                // 2. Agenții: extragere, verificare, plan, politică de autonomie, răspuns.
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
                    await _inboundRepository.UpdateAsync(message, autoSave: true, cancellationToken);
                    await uow.CompleteAsync(cancellationToken);
                    _status.LastError = result.Error;
                    await NotifyAsync(false);
                    return;
                }

                // 3. Ce e sigur se aplică acum; restul rămâne „Propusa” și așteaptă dispecerul.
                int autoApplied = 0, escalated = 0;
                foreach (var constraint in result.Constraints)
                {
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
                    if (constraint.Type == OrderConstraintTypes.Confirmation && constraint.ResolvesConstraintId != null)
                    {
                        var resolved = await _constraintRepository.FindAsync(constraint.ResolvesConstraintId.Value, cancellationToken: cancellationToken);
                        if (resolved?.State == OrderConstraintStates.Active)
                        {
                            resolved.Resolve(order);
                            await _constraintRepository.UpdateAsync(resolved, cancellationToken: cancellationToken);
                        }
                    }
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
                message.MarkDone(result.Constraints.Count, autoApplied, escalated, _clock.Now);

                // Fără LLM, „nicio constrângere” nu e de încredere: un client cunoscut nu scrie degeaba, deci un om verifică.
                var unanalyzed = result.Mode == "regex_fallback" && result.Constraints.Count == 0 && sender.ClientId != null;
                if (unanalyzed)
                {
                    message.State = InboundMessageStates.Escalated;
                    message.Summary = "LLM indisponibil: regulile nu au găsit nicio modificare; de verificat manual.";
                }

                // 4. Comunicarea sintetizată: răspunsul către client și, la nevoie, alerta pentru dispecer.
                if (!string.IsNullOrWhiteSpace(result.ReplyDraft) && message.Channel != InboundChannels.Manual)
                {
                    var reply = new OutboundMessage
                    {
                        InReplyToId = message.Id,
                        Kind = OutboundMessageKinds.ClientReply,
                        ToAddress = message.FromAddress,
                        ToName = message.FromName ?? sender.ClientName,
                        Subject = ReplySubject(message.Subject),
                        Body = result.ReplyDraft.Trim() + "\n\n" + Signature,
                        SentAt = _clock.Now,
                    };
                    await TrySendAsync(reply, message.ExternalId);
                    await _outboundRepository.InsertAsync(reply, autoSave: true, cancellationToken);
                    message.ReplyId = reply.Id;
                }

                var dispatcherEmail = _configuration["Mailbox:DispatcherEmail"];
                if ((escalated > 0 || unanalyzed) && !string.IsNullOrWhiteSpace(dispatcherEmail))
                {
                    var alert = new OutboundMessage
                    {
                        InReplyToId = message.Id,
                        Kind = OutboundMessageKinds.DispatcherAlert,
                        ToAddress = dispatcherEmail,
                        ToName = "Dispecerat",
                        Subject = unanalyzed
                            ? $"[SmartConcrete] Mesaj neanalizat (LLM indisponibil): {message.FromName ?? message.FromAddress}"
                            : $"[SmartConcrete] {escalated} modificări așteaptă decizia: {message.FromName ?? message.FromAddress}",
                        Body = BuildAlert(message, result.Constraints, unanalyzed ? message.Summary : null),
                        SentAt = _clock.Now,
                    };
                    await TrySendAsync(alert);
                    await _outboundRepository.InsertAsync(alert, autoSave: true, cancellationToken);
                }

                await _inboundRepository.UpdateAsync(message, autoSave: true, cancellationToken);
                await uow.CompleteAsync(cancellationToken);

                _status.LastProcessedAt = _clock.Now;
                _status.ProcessedTotal++;
                _status.LastError = null;
                await NotifyAsync(autoApplied > 0);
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

        // Trimite prin SMTP dacă e configurat (de exemplu serverul mock din python/agents/mailserver.py);
        // altfel mesajul rămâne doar în aplicație, în starea Mock.
        /// <param name="inReplyTo">Message-ID-ul emailului primit, ca răspunsul să apară în același fir la client.</param>
        private async Task TrySendAsync(OutboundMessage message, string? inReplyTo = null)
        {
            var smtp = _configuration.GetSection("Mailbox:Smtp");
            if (!smtp.GetValue("Enabled", false) || string.IsNullOrWhiteSpace(message.ToAddress))
            {
                message.State = OutboundMessageStates.Mock;
                return;
            }
            try
            {
                using var client = new SmtpClient(smtp["Host"] ?? "localhost", smtp.GetValue("Port", 1025)) { Timeout = 5000 };
                var from = new MailAddress(smtp["From"] ?? _configuration["Mailbox:PlantAddress"] ?? "dispecerat@smartconcrete.local",
                    smtp["FromName"] ?? "SmartConcrete Dispecerat", Encoding.UTF8);
                using var mail = new MailMessage(from, new MailAddress(message.ToAddress, message.ToName, Encoding.UTF8))
                {
                    Subject = message.Subject,
                    SubjectEncoding = Encoding.UTF8,
                    Body = message.Body,
                    BodyEncoding = Encoding.UTF8,
                    IsBodyHtml = false,
                };
                if (!string.IsNullOrWhiteSpace(inReplyTo))
                {
                    mail.Headers.Add("In-Reply-To", inReplyTo);
                    mail.Headers.Add("References", inReplyTo);
                }
                await client.SendMailAsync(mail);
                message.State = OutboundMessageStates.Sent;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Trimiterea prin SMTP a eșuat; mesajul rămâne în aplicație");
                message.State = OutboundMessageStates.Mock;
                message.Error = $"SMTP indisponibil: {ex.Message}";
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
                var outcome = c.AppliedBy == OrderConstraintAppliers.Agent ? "aplicată automat" : "așteaptă dispecerul";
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
            foreach (var c in constraints.Where(c => c.AppliedBy != OrderConstraintAppliers.Agent))
            {
                sb.AppendLine($"- {TypeLabels.GetValueOrDefault(c.Type, c.Type)} pe {c.OrderCode ?? "comandă neidentificată"}: {c.Description}");
                foreach (var reason in (c.DecisionReasons ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries))
                    sb.AppendLine($"    motiv: {reason}");
            }
            sb.AppendLine();
            sb.AppendLine("Deschideți „Centru de coordonare” în SmartConcrete pentru a aproba sau respinge.");
            return sb.ToString();
        }
    }
}
