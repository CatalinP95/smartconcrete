using System.Collections.Generic;

namespace MOPS.SmartConcrete.Agents
{
    // contractul JSON cu serviciul Python (schemas.py), snake_case
    internal record AgentOrder(string OrderCode, string Client, string Date, string? Time, decimal Volume, string Product,
        string Address, string Station, bool Pump);

    internal record AgentSlot(string Date, string Time, string Station, string Note);

    internal record AgentActiveConstraint(string Id, string OrderCode, string Type, string Description, string State,
        string? NewDate, string? NewTime, List<AgentSlot> Alternatives);

    internal record AgentSenderJson(string? Email, string? Name, string? Client, List<string> ClientOrderCodes);

    internal record AgentStationCapacity(string Code, decimal HourlyCapacityM3);

    internal record AgentCapacityModel(string WorkStart, string WorkEnd, int SlotMinutes, List<AgentStationCapacity> Stations,
        decimal DefaultStationCapacityM3, int TruckCount, decimal TruckCapacityM3, int TruckCycleMinutes, int PumpCount,
        decimal PourRateM3PerHour, int SearchDays, int MaxAlternatives);

    internal record AgentRequest(string Message, string ReceivedAt, List<AgentOrder> Orders, List<AgentActiveConstraint> ActiveConstraints,
        bool DraftReply, string Channel, string? Subject, AgentSenderJson? Sender, bool Autonomy, AgentCapacityModel? Capacity);

    internal record AgentUsage(int LlmCalls, int InputTokens, int OutputTokens);

    internal record AgentTraceStep(string Agent, string Title, string? Detail, int LlmCalls, int DurationMs);

    internal record AgentCapacityCheck(bool Ok, string Station, decimal LoadM3, decimal CapacityM3, int PumpsUsed, int PumpCount,
        int TrucksUsed, int TruckCount, string Detail);

    internal record AgentProposal(string Type, string? OrderCode, bool OrderFound, string? NewDate, string? NewTime, decimal? NewVolume,
        string? Description, string? Evidence, string? ResolvesConstraintId, string? LastResponsibleMoment, List<string> Warnings,
        string? Decision, List<string>? DecisionReasons, AgentCapacityCheck? Capacity, List<AgentSlot>? Alternatives);

    internal record AgentResponse(string Mode, List<AgentProposal> Proposals, string? ReplyDraft, AgentUsage Usage, int LatencyMs,
        List<AgentTraceStep>? Trace, string? FallbackReason);

    // --- planul cu capacitate ---
    internal record LookaheadRequestJson(string FromDate, int Days, List<AgentOrder> Orders, AgentCapacityModel Capacity);

    internal record SlotLoadJson(string Time, decimal LoadM3, decimal CapacityM3, int PumpsUsed, int TrucksUsed, List<string> Orders, string Status);

    internal record StationDayJson(string Station, decimal CapacityM3, List<SlotLoadJson> Slots);

    internal record DayPlanJson(string Date, string Weekday, int Orders, decimal VolumeM3, decimal MaxLoadPct, int Conflicts, List<StationDayJson> Stations);

    internal record LookaheadResponseJson(List<DayPlanJson> Days, AgentCapacityModel Capacity, int LatencyMs);

    // --- aprovizionarea ---
    internal record MaterialStateJson(string Code, string Name, string Unit, decimal Stock, decimal ReorderPoint, decimal MinOrderQty,
        decimal AutoMaxQty, int LeadTimeDays, string SupplierName, string SupplierEmail);

    internal record MaterialDemandJson(string Date, string MaterialCode, decimal Qty, List<string> OrderCodes);

    internal record IncomingSupplyJson(string MaterialCode, decimal Qty, string Date, string State);

    internal record SupplyPlanRequestJson(string Today, int HorizonDays, List<MaterialStateJson> Materials, List<MaterialDemandJson> Demand,
        List<IncomingSupplyJson> Incoming, bool Autonomy, bool DraftMessages, string PlantName);

    internal record ProjectionDayJson(string Date, decimal StockStart, decimal Demand, decimal Incoming, decimal StockEnd);

    internal record MaterialProjectionJson(string MaterialCode, string MaterialName, string Unit, List<ProjectionDayJson> Days,
        string? ShortageDate, string? CoveredUntil);

    internal record SupplyProposalJson(string MaterialCode, string MaterialName, string Unit, decimal Qty, string NeededBy, string OrderBy,
        string SupplierName, string SupplierEmail, string Reason, List<string> AffectedOrders, string Decision, List<string> DecisionReasons,
        string MessageSubject, string MessageBody);

    internal record SupplyPlanResponseJson(string Mode, List<SupplyProposalJson> Proposals, List<MaterialProjectionJson> Projections,
        AgentUsage Usage, int LatencyMs, List<AgentTraceStep>? Trace, string? FallbackReason);

    internal record SupplyOrderRefJson(string Id, string MaterialName, decimal Qty, string Unit, string NeededBy, string State);

    internal record SupplierReplyRequestJson(string Message, string? Subject, string SupplierName, string ReceivedAt, List<SupplyOrderRefJson> SupplyOrders);

    internal record SupplierReplyItemJson(string SupplyOrderId, string Outcome, string? ConfirmedDate, decimal? ConfirmedQty, string Note);

    internal record SupplierReplyResponseJson(string Mode, List<SupplierReplyItemJson> Items, AgentUsage Usage, int LatencyMs,
        List<AgentTraceStep>? Trace, string? FallbackReason);

    // --- evenimente externe ---
    internal record ExternalEventJson(string Kind, string Title, string Description, string StartsAt, string EndsAt, string? Station, string Severity);

    internal record EventAssessRequestJson(ExternalEventJson Event, string ReceivedAt, List<AgentOrder> Orders, AgentCapacityModel Capacity, bool DraftNotice);

    internal record EventImpactJson(string OrderCode, string Client, string Date, string? Time, string Risk, string Recommendation,
        AgentSlot? SuggestedSlot, string Reason);

    internal record EventAssessResponseJson(string Mode, List<EventImpactJson> Impacts, string? ClientNoticeDraft, AgentUsage Usage,
        int LatencyMs, List<AgentTraceStep>? Trace, string? FallbackReason);
}
