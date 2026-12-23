using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using MOPS.SmartConcrete.Mailbox.Dtos;

namespace MOPS.SmartConcrete.Supply.Dtos
{
    public class MaterialStockDto
    {
        public Guid Id { get; set; }
        public Guid ProductId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public decimal ReorderPoint { get; set; }
        public decimal MinOrderQty { get; set; }
        public decimal AutoOrderMaxQty { get; set; }
        public int LeadTimeDays { get; set; }
        public string? SupplierName { get; set; }
        public string? SupplierEmail { get; set; }
        public DateTime? LastDeliveryAt { get; set; }
        // din ultima proiecție
        public string? CoveredUntil { get; set; }
        public string? ShortageDate { get; set; }
        public decimal? DemandInHorizon { get; set; }
        public int PendingOrders { get; set; }
    }

    public class UpdateMaterialStockInput
    {
        public decimal Quantity { get; set; }
        public decimal ReorderPoint { get; set; }
        public decimal MinOrderQty { get; set; }
        public decimal AutoOrderMaxQty { get; set; }
        public int LeadTimeDays { get; set; }
        public string? SupplierName { get; set; }
        public string? SupplierEmail { get; set; }
    }

    public class SupplyOrderDto
    {
        public Guid Id { get; set; }
        public Guid MaterialStockId { get; set; }
        public string MaterialCode { get; set; } = string.Empty;
        public string MaterialName { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public DateTime NeededBy { get; set; }
        public DateTime OrderBy { get; set; }
        public string? SupplierName { get; set; }
        public string? SupplierEmail { get; set; }
        public string State { get; set; } = string.Empty;
        public string? Reason { get; set; }
        public List<string> AffectedOrders { get; set; } = new();
        public string? Decision { get; set; }
        public List<string> DecisionReasons { get; set; } = new();
        public string? SentBy { get; set; }
        public string? Mode { get; set; }
        public string? MessageSubject { get; set; }
        public string? MessageBody { get; set; }
        public Guid? OutboundMessageId { get; set; }
        public DateTime? SentAt { get; set; }
        public Guid? ReplyMessageId { get; set; }
        public string? SupplierOutcome { get; set; }
        public DateTime? ConfirmedDate { get; set; }
        public decimal? ConfirmedQty { get; set; }
        public string? SupplierNote { get; set; }
        public DateTime? DeliveredAt { get; set; }
        public DateTime CreationTime { get; set; }
    }

    public class GetSupplyOrdersInput
    {
        public string? StateFilter { get; set; }
        public int MaxResultCount { get; set; } = 100;
    }

    public class ProjectionDayDto
    {
        public string Date { get; set; } = string.Empty;
        public decimal StockStart { get; set; }
        public decimal Demand { get; set; }
        public decimal Incoming { get; set; }
        public decimal StockEnd { get; set; }
    }

    public class MaterialProjectionDto
    {
        public string MaterialCode { get; set; } = string.Empty;
        public string MaterialName { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public List<ProjectionDayDto> Days { get; set; } = new();
        public string? ShortageDate { get; set; }
        public string? CoveredUntil { get; set; }
    }

    public class SupplyStatusDto
    {
        public bool WorkerEnabled { get; set; }
        public int PollSeconds { get; set; }
        public bool Autonomy { get; set; }
        public int HorizonDays { get; set; }
        public DateTime? LastRunAt { get; set; }
        public string? LastTrigger { get; set; }
        public string? LastError { get; set; }
        public string? Mode { get; set; }
        public string? FallbackReason { get; set; }
        public int LastCreated { get; set; }
        public int LastAutoSent { get; set; }
        public List<MaterialProjectionDto> Projections { get; set; } = new();
        public List<TraceStepDto> Trace { get; set; } = new();
        public Dictionary<string, int> Counts { get; set; } = new();
    }
}
