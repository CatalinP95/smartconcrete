using System;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using MOPS.SmartConcrete.Orders;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace MOPS.SmartConcrete.OrderConstraints;

// constrângere extrasă de agenți dintr-un mesaj; agenții propun, dispecerul aprobă
public class OrderConstraint : AuditedAggregateRoot<Guid>
{
    public virtual Guid? OrderId { get; set; }

    [ForeignKey("OrderId")]
    public Order? OrderFk { get; set; }

    public virtual string? OrderCode { get; set; }

    public virtual string Type { get; set; }

    public virtual string State { get; set; } = OrderConstraintStates.Proposed;

    public virtual string? Description { get; set; }

    public virtual string SourceMessage { get; set; }

    public virtual DateTime ReceivedAt { get; set; }

    public virtual DateTime? ProposedDate { get; set; }

    public virtual string? ProposedTime { get; set; }

    public virtual decimal? ProposedVolume { get; set; }

    public virtual string? Evidence { get; set; }

    public virtual Guid? ResolvesConstraintId { get; set; }

    public virtual DateTime? LastResponsibleMoment { get; set; }

    public virtual string? Warnings { get; set; }

    public virtual string? Mode { get; set; }

    // mesajul din care provine (null la introducere manuală)
    public virtual Guid? InboundMessageId { get; set; }

    // decizia supervizorului: auto / escalate / negotiate + motive
    public virtual string? Decision { get; set; }

    public virtual string? DecisionReasons { get; set; }

    // agent sau dispecer
    public virtual string? AppliedBy { get; set; }

    // nota de capacitate și alternativele (JSON)
    public virtual string? CapacityNote { get; set; }

    public virtual string? Alternatives { get; set; }

    // evenimentul extern sursă
    public virtual Guid? ExternalEventId { get; set; }

    public bool IsOpen => State == OrderConstraintStates.Proposed || State == OrderConstraintStates.Negotiating;

    // aplică propunerea pe comandă
    public void ApplyTo(Order order, Guid? cancelledStatusId)
    {
        // dispecerul poate aplica și una în negociere (forțează)
        if (!IsOpen)
            throw new BusinessException("SmartConcrete:ConstraintNotProposed")
                .WithData("state", State);
        if (OrderId == null || order.Id != OrderId)
            throw new BusinessException("SmartConcrete:ConstraintWithoutOrder");

        switch (Type)
        {
            case OrderConstraintTypes.Postpone:
                if (ProposedDate == null && ProposedTime == null)
                    throw new BusinessException("SmartConcrete:PostponeWithoutDate");
                order.Date = ProposedDate?.Date ?? order.Date;
                order.Time = ProposedTime ?? order.Time;
                State = OrderConstraintStates.Applied;
                break;
            case OrderConstraintTypes.VolumeChange:
                if (ProposedVolume is not > 0)
                    throw new BusinessException("SmartConcrete:VolumeChangeWithoutVolume");
                order.RequestVolume = ProposedVolume.Value;
                State = OrderConstraintStates.Applied;
                break;
            case OrderConstraintTypes.Cancel:
                if (cancelledStatusId == null)
                    throw new BusinessException("SmartConcrete:CancelledStatusMissing");
                order.StatusId = cancelledStatusId;
                State = OrderConstraintStates.Applied;
                break;
            case OrderConstraintTypes.Restriction:
                order.Restrictions = string.IsNullOrWhiteSpace(order.Restrictions)
                    ? Description
                    : $"{order.Restrictions}; {Description}";
                State = OrderConstraintStates.Active;
                break;
            case OrderConstraintTypes.Risk:
                // riscul nu schimbă comanda, doar îl marcăm
                State = OrderConstraintStates.Applied;
                break;
            default:
                State = OrderConstraintStates.Applied;
                break;
        }
    }

    public void Reject()
    {
        if (!IsOpen)
            throw new BusinessException("SmartConcrete:ConstraintNotProposed")
                .WithData("state", State);
        State = OrderConstraintStates.Rejected;
    }

    // negocierea s-a încheiat (a acceptat sau a renunțat)
    public void CloseNegotiation(bool accepted)
    {
        if (State != OrderConstraintStates.Negotiating)
            throw new BusinessException("SmartConcrete:ConstraintNotNegotiating")
                .WithData("state", State);
        State = accepted ? OrderConstraintStates.Resolved : OrderConstraintStates.Rejected;
    }

    // închide o restricție activă
    public void Resolve(Order? order)
    {
        if (State != OrderConstraintStates.Active)
            throw new BusinessException("SmartConcrete:ConstraintNotActive")
                .WithData("state", State);
        State = OrderConstraintStates.Resolved;

        if (order != null && !string.IsNullOrWhiteSpace(order.Restrictions))
        {
            var remaining = order.Restrictions
                .Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Where(r => r != Description?.Trim());
            order.Restrictions = string.Join("; ", remaining);
        }
    }
}

// aceleași valori ca în schemas.py
public static class OrderConstraintTypes
{
    public const string Postpone = "amanare";
    public const string VolumeChange = "modificare_volum";
    public const string Cancel = "anulare";
    public const string Restriction = "restrictie";
    public const string Confirmation = "confirmare";
    // risc dintr-un eveniment extern
    public const string Risk = "risc";
}

public static class OrderConstraintDecisions
{
    public const string Auto = "auto";
    public const string Escalate = "escalate";
    // nu încape în capacitate; s-au propus alternative
    public const string Negotiate = "negotiate";
}

public static class OrderConstraintAppliers
{
    public const string Agent = "agent";
    public const string Dispatcher = "dispecer";
}

public static class OrderConstraintStates
{
    public const string Proposed = "Propusa";
    public const string Active = "Activa";
    public const string Applied = "Aplicata";
    public const string Rejected = "Respinsa";
    public const string Resolved = "Rezolvata";
    // așteaptă răspunsul clientului
    public const string Negotiating = "Negociere";
}
