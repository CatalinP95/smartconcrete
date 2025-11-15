using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace MOPS.SmartConcrete.ClientTypes;


    public class ClientType : AuditedAggregateRoot<Guid>
{

        public virtual string TipClient { get; set; }

    }
