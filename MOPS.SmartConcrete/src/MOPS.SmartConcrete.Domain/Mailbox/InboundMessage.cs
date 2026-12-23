using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace MOPS.SmartConcrete.Mailbox;

// mesaj sosit (email, simulator); workerul îl ia din starea Nou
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
    // client sau furnizor
    public virtual string Kind { get; set; } = InboundKinds.Client;

    public virtual string State { get; set; } = InboundMessageStates.New;
    public virtual int Attempts { get; set; }
    public virtual DateTime? ProcessedAt { get; set; }
    public virtual string? Error { get; set; }

    // expeditorul identificat
    public virtual Guid? ClientId { get; set; }
    public virtual string? ClientName { get; set; }
    public virtual string? SenderResolution { get; set; }

    // ce au făcut agenții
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
    public virtual int NegotiatedCount { get; set; }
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
        // reîncercăm de câteva ori, apoi Eroare
        State = Attempts >= maxAttempts ? InboundMessageStates.Failed : InboundMessageStates.New;
    }

    public void MarkDone(int proposals, int autoApplied, int escalated, DateTime now, int negotiated = 0)
    {
        ProposalsCount = proposals;
        AutoAppliedCount = autoApplied;
        EscalatedCount = escalated;
        NegotiatedCount = negotiated;
        ProcessedAt = now;
        Error = null;
        State = proposals == 0 ? InboundMessageStates.Irrelevant
            : escalated > 0 ? InboundMessageStates.Escalated
            : negotiated > 0 ? InboundMessageStates.Negotiating
            : InboundMessageStates.Processed;
    }
}
