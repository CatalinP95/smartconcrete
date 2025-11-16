
using System;
using System.ComponentModel.DataAnnotations.Schema;
using Volo.Abp.Domain.Entities.Auditing;
namespace MOPS.SmartConcrete.ContactLists;
public class ContactList : AuditedAggregateRoot<Guid>
{

        public virtual string FirstName { get; set; }

        public virtual string LastName { get; set; }

        public virtual string? Position { get; set; }

        public virtual string Phone { get; set; }

        public virtual string? Email { get; set; }

        public virtual string? Coments { get; set; }

        public virtual Guid? AddressId { get; set; }

        [ForeignKey("AddressId")]
        public Address.Address AddressesFk { get; set; }

    }
