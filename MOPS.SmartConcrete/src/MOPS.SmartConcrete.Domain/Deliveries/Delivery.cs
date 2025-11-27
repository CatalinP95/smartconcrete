

using MOPS.SmartConcrete.Orders;
using MOPS.SmartConcrete.Products;
using MOPS.SmartConcrete.Stations;
using MOPS.SmartConcrete.Statuses;
using System;
using System.ComponentModel.DataAnnotations.Schema;
using Volo.Abp.Domain.Entities.Auditing;

namespace MOPS.SmartConcrete.Deliveries;
public class Delivery : AuditedAggregateRoot<Guid>
    {

        public virtual DateTime Date { get; set; }

        public virtual string? NoticeExp { get; set; }

        public virtual decimal Qtty { get; set; }

        public virtual decimal Qtty2 { get; set; }

        public virtual string? Notice2 { get; set; }

        public virtual int CrtNo { get; set; }

        public virtual decimal QttyOrder { get; set; }

        public virtual decimal QttyDeliver { get; set; }

        public virtual decimal QttyReturn { get; set; }

        public virtual Guid? ClientId { get; set; }

        [ForeignKey("ClientId")]
        public ClientLists.ClientList ClientListsFk { get; set; }

        public virtual Guid? ProductId { get; set; }

        [ForeignKey("ProductId")]
        public Product ProductFk { get; set; }

        public string  Car { get; set; }

        public string Driver { get; set; }

        public virtual Guid? StationId { get; set; }

        [ForeignKey("StationId")]
        public Station StationFk { get; set; }

        public virtual Guid? OrderId { get; set; }

        [ForeignKey("OrderId")]
        public Order OrderFk { get; set; }

        public virtual Guid? StatusId { get; set; }

        [ForeignKey("StatusId")]
        public Status StatusFk { get; set; }

    }
