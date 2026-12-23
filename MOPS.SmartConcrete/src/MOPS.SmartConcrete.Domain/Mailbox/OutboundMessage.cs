using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace MOPS.SmartConcrete.Mailbox;

// mesaj trimis de sistem: răspuns către client, alertă pentru dispecer, comandă către furnizor
public class OutboundMessage : AuditedAggregateRoot<Guid>
{
    public virtual Guid? InReplyToId { get; set; }
    public virtual string Kind { get; set; } = OutboundMessageKinds.ClientReply;
    public virtual string? ToAddress { get; set; }
    public virtual string? ToName { get; set; }
    public virtual string Subject { get; set; } = string.Empty;
    public virtual string Body { get; set; } = string.Empty;
    public virtual string State { get; set; } = OutboundMessageStates.Mock;
    public virtual DateTime SentAt { get; set; }
    public virtual string? Error { get; set; }
}
