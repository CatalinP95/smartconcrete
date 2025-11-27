using MOPS.SmartConcrete.Products;
using MOPS.SmartConcrete.Statuses;
using System;
using System.ComponentModel.DataAnnotations.Schema;
using Volo.Abp.Domain.Entities.Auditing;

namespace MOPS.SmartConcrete.Orders;
public class Order : AuditedAggregateRoot<Guid>
    {
        public virtual DateTime Date { get; set; }

        public virtual string? Time { get; set; }

        public virtual string OrderCode { get; set; }

        public virtual decimal RequestVolume { get; set; }

        public virtual decimal DeliveredVolume { get; set; }

        public virtual string? Pump { get; set; }

        public virtual Guid? ElementId { get; set; }

        [ForeignKey("ElementId")]
        public Elements.Element? ElementFk { get; set; }

        public virtual string? Phone { get; set; }

        public virtual string? ContactPerson { get; set; }

        public virtual string? Restrictions { get; set; }

        public virtual Guid? ClientId { get; set; }

        [ForeignKey("ClientId")]
        public ClientLists.ClientList ClientListsFk { get; set; }

        public virtual Guid? AddressId { get; set; }

        [ForeignKey("AddressId")]
        public Address.Address AddressFk { get; set; }

        public virtual Guid? ProductId { get; set; }

        [ForeignKey("ProductId")]
        public Product ProductFk { get; set; }


        public virtual Guid? StatusId { get; set; }

        [ForeignKey("StatusId")]
        public Status StatusFk { get; set; }

        public virtual string? Obs { get; set; }

        public virtual bool? IsExported { get; set; }

    }
