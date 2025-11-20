using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace MOPS.SmartConcrete.StatusTypes;
public class StatusType : AuditedAggregateRoot<Guid>
{

        public virtual string Name { get; set; }

        public virtual string Code { get; set; }

    }
