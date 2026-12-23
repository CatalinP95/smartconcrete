using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using MOPS.SmartConcrete.OrderConstraints.Dtos;

namespace MOPS.SmartConcrete.Mailbox.Dtos
{
    public class TraceStepDto
    {
        public string Agent { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Detail { get; set; } = string.Empty;
        public int LlmCalls { get; set; }
        public int DurationMs { get; set; }
    }

    public class InboundMessageDto
    {
        public Guid Id { get; set; }
        public string Channel { get; set; } = string.Empty;
        public string? FromAddress { get; set; }
        public string? FromName { get; set; }
        public string? ToAddress { get; set; }
        public string? Subject { get; set; }
        public string Body { get; set; } = string.Empty;
        public DateTime ReceivedAt { get; set; }
        public string State { get; set; } = string.Empty;
        public int Attempts { get; set; }
        public DateTime? ProcessedAt { get; set; }
        public string? Error { get; set; }
        public Guid? ClientId { get; set; }
        public string? ClientName { get; set; }
        public string? SenderResolution { get; set; }
        public string? Mode { get; set; }
        public string? FallbackReason { get; set; }
        public int LlmCalls { get; set; }
        public int InputTokens { get; set; }
        public int OutputTokens { get; set; }
        public int LatencyMs { get; set; }
        public int ProposalsCount { get; set; }
        public int AutoAppliedCount { get; set; }
        public int EscalatedCount { get; set; }
        public int NegotiatedCount { get; set; }
        public string? Summary { get; set; }
        public Guid? ReplyId { get; set; }
        public DateTime CreationTime { get; set; }
        // client sau furnizor
        public string Kind { get; set; } = "client";
    }

    public class InboundMessageDetailDto : InboundMessageDto
    {
        public List<TraceStepDto> Trace { get; set; } = new();
        public List<OrderConstraintDto> Constraints { get; set; } = new();
        public OutboundMessageDto? Reply { get; set; }
    }

    public class OutboundMessageDto
    {
        public Guid Id { get; set; }
        public Guid? InReplyToId { get; set; }
        public string Kind { get; set; } = string.Empty;
        public string? ToAddress { get; set; }
        public string? ToName { get; set; }
        public string Subject { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public string State { get; set; } = string.Empty;
        public DateTime SentAt { get; set; }
        public string? Error { get; set; }
    }

    public class GetInboundInput
    {
        public string? StateFilter { get; set; }
        public int MaxResultCount { get; set; } = 100;
    }

    // endpoint anonim, protejat cu cheie (server SMTP mock / simulator)
    public class ReceiveMessageInput
    {
        public string? ApiKey { get; set; }
        public string? Channel { get; set; }
        public string? FromAddress { get; set; }
        public string? FromName { get; set; }
        public string? ToAddress { get; set; }
        public string? Subject { get; set; }
        [Required]
        public string Body { get; set; } = string.Empty;
        public DateTime? ReceivedAt { get; set; }
        public string? ExternalId { get; set; }
    }

    public class SimulateScenarioInput
    {
        [Required]
        public string Scenario { get; set; } = string.Empty;
    }

    public class ScenarioInfoDto
    {
        public string Key { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Expected { get; set; } = string.Empty;
    }

    public class MailboxStatusDto
    {
        public bool WorkerEnabled { get; set; }
        public bool Autonomy { get; set; }
        public int PollSeconds { get; set; }
        public DateTime? LastRunAt { get; set; }
        public DateTime? LastProcessedAt { get; set; }
        public string? LastError { get; set; }
        public int ProcessedTotal { get; set; }
        public string AgentServiceUrl { get; set; } = string.Empty;
        public bool AgentServiceOnline { get; set; }
        public string? AgentServiceModel { get; set; }
        public bool? AgentServiceHasKey { get; set; }
        public string PlantAddress { get; set; } = string.Empty;
        public bool SmtpEnabled { get; set; }
        public string? SmtpTarget { get; set; }
        public Dictionary<string, int> Counts { get; set; } = new();
        public List<ScenarioInfoDto> Scenarios { get; set; } = new();
    }
}
