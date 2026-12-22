using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace MOPS.SmartConcrete.Mailbox;

// Un mesaj sosit singur în sistem (email, SMS, simulator): intrarea buclei agentice.
// Workerul de fundal îl ia din starea Nou, îl dă agenților, aplică ce e sigur și escaladează restul.
public class InboundMessage : AuditedAggregateRoot<Guid>
{
    public virtual string Channel { get; set; } = InboundChannels.Email;
    public virtual string? FromAddress { get; set; }
    public virtual string? FromName { get; set; }
    public virtual string? ToAddress { get; set; }
    public virtual string? Subject { get; set; }
    public virtual string Body { get; set; } = string.Empty;
    public virtual DateTime ReceivedAt { get; set; }
    public virtual string? ExternalId { get; set; }

    public virtual string State { get; set; } = InboundMessageStates.New;
    public virtual int Attempts { get; set; }
    public virtual DateTime? ProcessedAt { get; set; }
    public virtual string? Error { get; set; }

    // Expeditorul, așa cum l-a identificat sistemul (după adresă sau nume).
    public virtual Guid? ClientId { get; set; }
    public virtual string? ClientName { get; set; }
    public virtual string? SenderResolution { get; set; }

    // Ce au făcut agenții: varianta, jurnalul pașilor, consumul.
    public virtual string? Mode { get; set; }
    public virtual string? FallbackReason { get; set; }
    public virtual int LlmCalls { get; set; }
    public virtual int InputTokens { get; set; }
    public virtual int OutputTokens { get; set; }
    public virtual int LatencyMs { get; set; }
    public virtual string? TraceJson { get; set; }

    public virtual int ProposalsCount { get; set; }
    public virtual int AutoAppliedCount { get; set; }
    public virtual int EscalatedCount { get; set; }
    public virtual string? Summary { get; set; }

    public virtual Guid? ReplyId { get; set; }

    public bool CanBeProcessed => State == InboundMessageStates.New || State == InboundMessageStates.Failed;

    public void MarkProcessing()
    {
        State = InboundMessageStates.Processing;
        Attempts++;
        Error = null;
    }

    public void MarkFailed(string error, int maxAttempts)
    {
        Error = error.Length > 2000 ? error[..2000] : error;
        // Reîncercăm automat de câteva ori (serviciul de agenți poate fi pornit mai târziu), apoi rămâne în Eroare.
        State = Attempts >= maxAttempts ? InboundMessageStates.Failed : InboundMessageStates.New;
    }

    public void MarkDone(int proposals, int autoApplied, int escalated, DateTime now)
    {
        ProposalsCount = proposals;
        AutoAppliedCount = autoApplied;
        EscalatedCount = escalated;
        ProcessedAt = now;
        Error = null;
        State = proposals == 0 ? InboundMessageStates.Irrelevant
            : escalated > 0 ? InboundMessageStates.Escalated
            : InboundMessageStates.Processed;
    }
}
