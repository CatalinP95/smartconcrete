using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace MOPS.SmartConcrete.Supply;

// comandă de materiale către furnizor, propusă de agent
public class SupplyOrder : AuditedAggregateRoot<Guid>
{
    public virtual Guid MaterialStockId { get; set; }
    public virtual string MaterialCode { get; set; } = string.Empty;
    public virtual string MaterialName { get; set; } = string.Empty;
    public virtual string Unit { get; set; } = string.Empty;
    public virtual decimal Quantity { get; set; }

    // când trebuie să ajungă / până când trebuie lansată
    public virtual DateTime NeededBy { get; set; }
    public virtual DateTime OrderBy { get; set; }

    public virtual string? SupplierName { get; set; }
    public virtual string? SupplierEmail { get; set; }

    public virtual string State { get; set; } = SupplyOrderStates.Proposed;
    public virtual string? Reason { get; set; }
    public virtual string? AffectedOrders { get; set; }

    // decizia și cine a lansat-o
    public virtual string? Decision { get; set; }
    public virtual string? DecisionReasons { get; set; }
    public virtual string? SentBy { get; set; }
    public virtual string? Mode { get; set; }

    public virtual string? MessageSubject { get; set; }
    public virtual string? MessageBody { get; set; }
    public virtual Guid? OutboundMessageId { get; set; }
    public virtual DateTime? SentAt { get; set; }

    // Răspunsul furnizorului.
    public virtual Guid? ReplyMessageId { get; set; }
    public virtual string? SupplierOutcome { get; set; }
    public virtual DateTime? ConfirmedDate { get; set; }
    public virtual decimal? ConfirmedQty { get; set; }
    public virtual string? SupplierNote { get; set; }
    public virtual DateTime? DeliveredAt { get; set; }

    public bool IsPending => State is SupplyOrderStates.Proposed or SupplyOrderStates.Sent or SupplyOrderStates.Confirmed or SupplyOrderStates.Delayed;

    public void MarkSent(string by, Guid? outboundId, DateTime now)
    {
        if (State != SupplyOrderStates.Proposed)
            throw new BusinessException("SmartConcrete:SupplyOrderNotProposed").WithData("state", State);
        State = SupplyOrderStates.Sent;
        SentBy = by;
        OutboundMessageId = outboundId;
        SentAt = now;
    }

    public void Reject(string by)
    {
        if (!IsPending)
            throw new BusinessException("SmartConcrete:SupplyOrderNotPending").WithData("state", State);
        State = SupplyOrderStates.Rejected;
        SentBy ??= by;
    }

    // aplică răspunsul; true = livrarea nu mai acoperă nevoia
    public bool ApplySupplierReply(string outcome, DateTime? confirmedDate, decimal? confirmedQty, string? note, Guid replyMessageId)
    {
        SupplierOutcome = outcome;
        SupplierNote = note;
        ReplyMessageId = replyMessageId;
        ConfirmedDate = confirmedDate;
        ConfirmedQty = confirmedQty;
        switch (outcome)
        {
            case SupplyOutcomes.Confirmed:
                State = SupplyOrderStates.Confirmed;
                return false;
            case SupplyOutcomes.Partial:
                State = SupplyOrderStates.Confirmed;
                return confirmedQty.HasValue && confirmedQty.Value < Quantity;
            case SupplyOutcomes.Delayed:
                State = SupplyOrderStates.Delayed;
                return confirmedDate == null || confirmedDate.Value.Date > NeededBy.Date;
            case SupplyOutcomes.Rejected:
                State = SupplyOrderStates.Rejected;
                return true;
            default:
                return false;
        }
    }

    public void MarkDelivered(DateTime now)
    {
        if (!IsPending)
            throw new BusinessException("SmartConcrete:SupplyOrderNotPending").WithData("state", State);
        State = SupplyOrderStates.Delivered;
        DeliveredAt = now;
    }

    // ce intră în proiecție
    public decimal ExpectedQuantity => ConfirmedQty ?? Quantity;
    public DateTime ExpectedDate => ConfirmedDate ?? NeededBy;
}
