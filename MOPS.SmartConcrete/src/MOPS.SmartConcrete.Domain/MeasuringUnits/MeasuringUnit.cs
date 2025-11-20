using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace MOPS.SmartConcrete.MeasuringUnits;

public class MeasuringUnit : AuditedAggregateRoot<Guid>
{

    public virtual string Code { get; set; }

    public virtual string Name { get; set; }

}