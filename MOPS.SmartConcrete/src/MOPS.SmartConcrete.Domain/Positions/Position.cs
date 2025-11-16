
using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace MOPS.SmartConcrete.Positions;
    public class Position : AuditedAggregateRoot<Guid>
    {

        public virtual string Name { get; set; }

    }
