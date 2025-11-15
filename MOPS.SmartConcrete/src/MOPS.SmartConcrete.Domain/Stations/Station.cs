
using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace MOPS.SmartConcrete.Stations;
public class Station : AuditedAggregateRoot<Guid>
{

    public virtual string Name { get; set; }

    public virtual string Address { get; set; }

    public virtual string Code { get; set; }

}
