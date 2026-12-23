using System;
using System.Linq;
using MOPS.SmartConcrete.Agents;
using MOPS.SmartConcrete.OrderConstraints.Dtos;

namespace MOPS.SmartConcrete.OrderConstraints
{
    public static class OrderConstraintDtoMapper
    {
        public static OrderConstraintDto ToDto(OrderConstraint c) => new()
        {
            Id = c.Id,
            OrderId = c.OrderId,
            OrderCode = c.OrderCode,
            ClientName = c.OrderFk?.ClientListsFk?.NumeClient,
            OrderDate = c.OrderFk?.Date,
            OrderTime = c.OrderFk?.Time,
            OrderVolume = c.OrderFk?.RequestVolume,
            Type = c.Type,
            State = c.State,
            Description = c.Description,
            SourceMessage = c.SourceMessage,
            ReceivedAt = c.ReceivedAt,
            ProposedDate = c.ProposedDate,
            ProposedTime = c.ProposedTime,
            ProposedVolume = c.ProposedVolume,
            Evidence = c.Evidence,
            ResolvesConstraintId = c.ResolvesConstraintId,
            LastResponsibleMoment = c.LastResponsibleMoment,
            Warnings = string.IsNullOrEmpty(c.Warnings) ? new() : c.Warnings.Split('\n').ToList(),
            Mode = c.Mode,
            CreationTime = c.CreationTime,
            Decision = c.Decision,
            DecisionReasons = string.IsNullOrEmpty(c.DecisionReasons) ? new() : c.DecisionReasons.Split('\n').ToList(),
            AppliedBy = c.AppliedBy,
            InboundMessageId = c.InboundMessageId,
            CapacityNote = c.CapacityNote,
            Alternatives = AgentAnalysisService.ReadAlternatives(c.Alternatives),
            ExternalEventId = c.ExternalEventId,
        };
    }
}
