using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace MOPS.SmartConcrete.ItemTypes;
public class ItemType : AuditedAggregateRoot<Guid>
{

    public virtual string Code { get; set; }

    public virtual string Name { get; set; }

}