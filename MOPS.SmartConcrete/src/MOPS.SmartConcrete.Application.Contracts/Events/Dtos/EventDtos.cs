using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using MOPS.SmartConcrete.Mailbox.Dtos;
using MOPS.SmartConcrete.OrderConstraints.Dtos;

namespace MOPS.SmartConcrete.Events.Dtos
{
    public class EventImpactDto
    {
        public string OrderCode { get; set; } = string.Empty;
        public string Client { get; set; } = string.Empty;
        public string Date { get; set; } = string.Empty;
        public string? Time { get; set; }
        public string Risk { get; set; } = string.Empty;
        public string Recommendation { get; set; } = string.Empty;
        public string? SuggestedDate { get; set; }
        public string? SuggestedTime { get; set; }
        public string? SuggestedStation { get; set; }
        public string Reason { get; set; } = string.Empty;
    }

    public class ExternalEventDto
    {
        public Guid Id { get; set; }
        public string Kind { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime StartsAt { get; set; }
        public DateTime EndsAt { get; set; }
        public string? Station { get; set; }
        public string Severity { get; set; } = string.Empty;
        public string? Source { get; set; }
        public DateTime ReceivedAt { get; set; }
        public string State { get; set; } = string.Empty;
        public string? Error { get; set; }
        public string? Mode { get; set; }
        public string? FallbackReason { get; set; }
        public int AffectedCount { get; set; }
        public string? ClientNoticeDraft { get; set; }
        public int LlmCalls { get; set; }
        public DateTime? AssessedAt { get; set; }
        public DateTime? NotifiedAt { get; set; }
        public int NotifiedClients { get; set; }
        public List<EventImpactDto> Impacts { get; set; } = new();
        public List<TraceStepDto> Trace { get; set; } = new();
        public List<OrderConstraintDto> Constraints { get; set; } = new();
    }

    // webhook pentru surse externe; anonim, cu cheie
    public class ReceiveEventInput
    {
        public string? ApiKey { get; set; }
        public string? Kind { get; set; }
        [Required]
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime StartsAt { get; set; }
        public DateTime EndsAt { get; set; }
        public string? Station { get; set; }
        public string? Severity { get; set; }
        public string? Source { get; set; }
    }

    public class SimulateEventInput
    {
        [Required]
        public string Scenario { get; set; } = string.Empty;
    }

    public class EventScenarioDto
    {
        public string Key { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
    }
}
