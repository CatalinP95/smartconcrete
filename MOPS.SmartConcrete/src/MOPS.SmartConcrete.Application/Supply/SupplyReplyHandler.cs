using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using MOPS.SmartConcrete.Agents;
using MOPS.SmartConcrete.Mailbox;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Timing;

namespace MOPS.SmartConcrete.Supply
{
    // răspunsul furnizorului: actualizează comanda; alertă dacă livrarea nu mai acoperă nevoia
    public class SupplyReplyHandler : ITransientDependency
    {
        private readonly IRepository<SupplyOrder, Guid> _supplyRepository;
        private readonly IRepository<OutboundMessage, Guid> _outboundRepository;
        private readonly PlanningAgentClient _client;
        private readonly OutboundMailer _mailer;
        private readonly IClock _clock;

        public SupplyReplyHandler(IRepository<SupplyOrder, Guid> supplyRepository, IRepository<OutboundMessage, Guid> outboundRepository,
            PlanningAgentClient client, OutboundMailer mailer, IClock clock)
        {
            _supplyRepository = supplyRepository;
            _outboundRepository = outboundRepository;
            _client = client;
            _mailer = mailer;
            _clock = clock;
        }

        // true = trebuie recalculat planul
        public async Task<bool> HandleAsync(InboundMessage message, SupplierResolution supplier, CancellationToken cancellationToken = default)
        {
            message.Kind = InboundKinds.Supplier;
            message.ClientName = supplier.SupplierName;
            message.SenderResolution = $"furnizor ({supplier.How})";

            var open = await _supplyRepository.GetListAsync(s =>
                (s.State == SupplyOrderStates.Sent || s.State == SupplyOrderStates.Confirmed || s.State == SupplyOrderStates.Delayed)
                && (s.SupplierEmail == supplier.SupplierEmail || s.MaterialStockId == supplier.MaterialStockId), cancellationToken: cancellationToken);
            // referința din emailul nostru
            var referenced = open.Where(o => message.Body.Contains(o.Id.ToString("N"), StringComparison.OrdinalIgnoreCase)).ToList();
            if (referenced.Count > 0)
                open = referenced;

            if (open.Count == 0)
            {
                message.Summary = "Furnizor cunoscut, dar nicio comandă de aprovizionare deschisă către el.";
                message.MarkDone(0, 0, 0, _clock.Now);
                message.State = InboundMessageStates.Escalated;
                return false;
            }

            var call = await _client.ParseSupplierReplyAsync(new SupplierReplyRequestJson(
                message.Body, message.Subject, supplier.SupplierName,
                message.ReceivedAt.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture),
                open.Select(o => new SupplyOrderRefJson(o.Id.ToString(), o.MaterialName, o.Quantity, o.Unit,
                    o.NeededBy.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), o.State)).ToList()));
            if (!call.Success || call.Value == null)
                throw new InvalidOperationException(call.Error ?? "Agentul de aprovizionare nu a răspuns.");

            var result = call.Value;
            message.Mode = result.Mode;
            message.FallbackReason = result.FallbackReason;
            message.LlmCalls = result.Usage.LlmCalls;
            message.InputTokens = result.Usage.InputTokens;
            message.OutputTokens = result.Usage.OutputTokens;
            message.LatencyMs = result.LatencyMs;
            message.TraceJson = JsonSerializer.Serialize(AgentAnalysisService.ToTrace(result.Trace));

            var problems = new List<SupplyOrder>();
            var summary = new List<string>();
            foreach (var item in result.Items)
            {
                var order = open.FirstOrDefault(o => o.Id.ToString() == item.SupplyOrderId);
                if (order == null)
                    continue;
                var date = AgentAnalysisService.ParseDate(item.ConfirmedDate, "yyyy-MM-dd");
                var atRisk = order.ApplySupplierReply(item.Outcome, date, item.ConfirmedQty, item.Note, message.Id);
                await _supplyRepository.UpdateAsync(order, autoSave: true, cancellationToken);
                summary.Add($"{order.MaterialName}: {item.Outcome}" + (date != null ? $" {date:dd.MM}" : "") + (item.ConfirmedQty != null ? $" {item.ConfirmedQty:0} {order.Unit}" : ""));
                if (atRisk)
                    problems.Add(order);
            }

            message.Summary = summary.Count > 0 ? string.Join("; ", summary) : "Răspunsul nu se referă la nicio comandă deschisă.";
            message.MarkDone(result.Items.Count, result.Items.Count - problems.Count, problems.Count, _clock.Now);
            if (result.Items.Count == 0 || result.Items.All(i => i.Outcome == SupplyOutcomes.Unclear))
                message.State = InboundMessageStates.Escalated;

            if (problems.Count > 0 && !string.IsNullOrWhiteSpace(_mailer.DispatcherEmail))
            {
                var sb = new StringBuilder();
                sb.AppendLine($"Furnizorul {supplier.SupplierName} nu poate livra la termen:");
                sb.AppendLine();
                foreach (var o in problems)
                    sb.AppendLine($"- {o.MaterialName} {o.Quantity:0} {o.Unit}, necesar până pe {o.NeededBy:dd.MM.yyyy}: {o.SupplierOutcome}"
                                  + (o.ConfirmedDate != null ? $", livrare pe {o.ConfirmedDate:dd.MM.yyyy}" : "")
                                  + (string.IsNullOrWhiteSpace(o.AffectedOrders) ? "" : $" (comenzi afectate: {o.AffectedOrders})"));
                sb.AppendLine();
                sb.AppendLine("Agentul de aprovizionare recalculează planul; verificați „Plan și aprovizionare”.");
                var alert = new OutboundMessage
                {
                    InReplyToId = message.Id,
                    Kind = OutboundMessageKinds.DispatcherAlert,
                    ToAddress = _mailer.DispatcherEmail,
                    ToName = "Dispecerat",
                    Subject = $"[SmartConcrete] Aprovizionare în pericol: {supplier.SupplierName}",
                    Body = sb.ToString(),
                    SentAt = _clock.Now,
                };
                await _mailer.SendAsync(alert);
                await _outboundRepository.InsertAsync(alert, autoSave: true, cancellationToken);
            }
            return problems.Count > 0;
        }
    }
}
