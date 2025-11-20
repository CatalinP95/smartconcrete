
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Volo.Abp.Domain.Entities.Auditing;

namespace MOPS.SmartConcrete.Statuses;

    public class Status : AuditedAggregateRoot<Guid>
{

        public virtual string Name { get; set; }

        public virtual string Color { get; set; }

        public virtual string Code { get; set; }

        public virtual Guid? StatusTypeId { get; set; }

        [ForeignKey("StatusTypeId")]
        public StatusTypes.StatusType StatusTypeFk { get; set; }

    }
