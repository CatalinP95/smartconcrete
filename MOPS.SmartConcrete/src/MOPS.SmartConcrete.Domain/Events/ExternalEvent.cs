using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace MOPS.SmartConcrete.Events;

// eveniment extern (vreme, trafic, stație) primit prin webhook sau din simulator
public class ExternalEvent : AuditedAggregateRoot<Guid>
{
    public virtual string Kind { get; set; } = ExternalEventKinds.Other;
    public virtual string Title { get; set; } = string.Empty;
    public virtual string? Description { get; set; }
    public virtual DateTime StartsAt { get; set; }
    public virtual DateTime EndsAt { get; set; }
    public virtual string? Station { get; set; }
    public virtual string Severity { get; set; } = "mediu";
    public virtual string? Source { get; set; }
    public virtual DateTime ReceivedAt { get; set; }

    public virtual string State { get; set; } = ExternalEventStates.New;
    public virtual string? Error { get; set; }
    public virtual string? Mode { get; set; }
    public virtual string? FallbackReason { get; set; }
    public virtual string? ImpactsJson { get; set; }
    public virtual int AffectedCount { get; set; }
    public virtual string? ClientNoticeDraft { get; set; }
    public virtual string? TraceJson { get; set; }
    public virtual int LlmCalls { get; set; }
    public virtual DateTime? AssessedAt { get; set; }
    public virtual DateTime? NotifiedAt { get; set; }
    public virtual int NotifiedClients { get; set; }
}

public static class ExternalEventKinds
{
    public const string Weather = "vreme";
    public const string Traffic = "trafic";
    public const string Station = "statie";
    public const string Other = "altul";
}

public static class ExternalEventStates
{
    public const string New = "Nou";
    public const string Assessed = "Evaluat";
    public const string Notified = "Notificat";
    public const string Closed = "Inchis";
    public const string Failed = "Eroare";
}
