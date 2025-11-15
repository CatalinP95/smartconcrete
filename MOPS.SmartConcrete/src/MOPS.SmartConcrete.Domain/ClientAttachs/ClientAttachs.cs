using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace MOPS.SmartConcrete.ClientAttachs;

    public class ClientAttachs : AuditedAggregateRoot<Guid>
{


        public virtual byte[] FileByte { get; set; } 

        public virtual string Name { get; set; }

        public virtual Guid? ClientListId { get; set; }
    }
