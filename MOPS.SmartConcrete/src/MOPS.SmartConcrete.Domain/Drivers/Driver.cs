
using System;
using System.ComponentModel.DataAnnotations.Schema;
using Volo.Abp.Domain.Entities.Auditing;

namespace MOPS.SmartConcrete.Drivers;

public class Driver : AuditedAggregateRoot<Guid>
{

    public virtual string FirstName { get; set; }

    public virtual string LastName { get; set; }

    public virtual string LicenseNumber { get; set; }

    public virtual string PhoneNumber { get; set; }

    public virtual string Email { get; set; }

    public virtual DateTime HireDate { get; set; }

    public virtual bool IsActive { get; set; }

    public virtual Guid? PositionId { get; set; }

    [ForeignKey("PositionId")]
    public Positions.Position PositionFk { get; set; }

    public virtual Guid? CarId { get; set; }

    [ForeignKey("CarId")]
    public Cars.Car CarFk { get; set; }

}
