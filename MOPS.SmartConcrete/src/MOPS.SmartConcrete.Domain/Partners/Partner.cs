
using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace MOPS.SmartConcrete.Partners;

public class Partner : AuditedAggregateRoot<Guid>
{
    public virtual Guid Id { get; set; }
    public virtual string Name { get; set; }

}
