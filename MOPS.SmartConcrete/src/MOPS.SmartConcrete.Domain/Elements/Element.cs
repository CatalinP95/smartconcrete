using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace MOPS.SmartConcrete.Elements;


public class Element : AuditedAggregateRoot<Guid>
{

    public virtual string Name { get; set; }

    public virtual bool IsActive { get; set; }

}