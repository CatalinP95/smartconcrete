using System;
using System.ComponentModel.DataAnnotations.Schema;
using Volo.Abp.Domain.Entities.Auditing;

namespace MOPS.SmartConcrete.ClientXCodes;

    public class ClientXCode : AuditedAggregateRoot<Guid>
{

        public virtual Guid? AddressId { get; set; }

        [ForeignKey("AddressId")]
        public Address.Address AddressesFk { get; set; }

        public virtual Guid? ProductId { get; set; }

        [ForeignKey("ProductId")]
        public Products.Product ProductFk { get; set; }

    }
