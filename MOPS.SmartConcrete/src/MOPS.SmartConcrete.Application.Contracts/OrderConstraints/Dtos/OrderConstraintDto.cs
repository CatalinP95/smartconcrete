using System;
using System.Collections.Generic;

namespace MOPS.SmartConcrete.OrderConstraints.Dtos
{
    public class OrderConstraintDto
    {
        public Guid Id { get; set; }
        public Guid? OrderId { get; set; }
        public string? OrderCode { get; set; }
        public string? ClientName { get; set; }
        public DateTime? OrderDate { get; set; }
        public string? OrderTime { get; set; }
        public decimal? OrderVolume { get; set; }
        public string Type { get; set; }
        public string State { get; set; }
        public string? Description { get; set; }
        public string SourceMessage { get; set; }
        public DateTime ReceivedAt { get; set; }
        public DateTime? ProposedDate { get; set; }
        public string? ProposedTime { get; set; }
        public decimal? ProposedVolume { get; set; }
        public string? Evidence { get; set; }
        public Guid? ResolvesConstraintId { get; set; }
        public DateTime? LastResponsibleMoment { get; set; }
        public List<string> Warnings { get; set; } = new();
        public string? Mode { get; set; }
        public DateTime CreationTime { get; set; }
        // decizia agentului: auto, negotiate sau escalate
        public string? Decision { get; set; }
        public List<string> DecisionReasons { get; set; } = new();
        public string? AppliedBy { get; set; }
        public Guid? InboundMessageId { get; set; }
        public string? CapacityNote { get; set; }
        public List<AlternativeSlotDto> Alternatives { get; set; } = new();
        public Guid? ExternalEventId { get; set; }
    }

    public class AlternativeSlotDto
    {
        public string Date { get; set; } = string.Empty;
        public string Time { get; set; } = string.Empty;
        public string? Station { get; set; }
        public string? Note { get; set; }
    }

    public class GetAllOrderConstraintsInput
    {
        public string? StateFilter { get; set; }
    }

    public class AnalyzeMessageInput
    {
        public string Message { get; set; }

        public DateTime? ReceivedAt { get; set; }

        // multi_agent (implicit), single_agent sau regex
        public string? Mode { get; set; }
    }

    public class AnalyzeMessageOutput
    {
        public bool Success { get; set; }
        public string? Error { get; set; }
        public List<OrderConstraintDto> Proposals { get; set; } = new();
        public string? ReplyDraft { get; set; }
        public int LlmCalls { get; set; }
        public int InputTokens { get; set; }
        public int OutputTokens { get; set; }
        public int LatencyMs { get; set; }
        public string? Mode { get; set; }
        // setat când s-a mers pe fallback (fără LLM)
        public string? FallbackReason { get; set; }
        public List<MOPS.SmartConcrete.Mailbox.Dtos.TraceStepDto> Trace { get; set; } = new();
    }
}
