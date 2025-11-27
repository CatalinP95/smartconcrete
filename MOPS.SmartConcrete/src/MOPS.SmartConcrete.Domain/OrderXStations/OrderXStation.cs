using MOPS.SmartConcrete.Orders;
using MOPS.SmartConcrete.Stations;
using System;
using System.ComponentModel.DataAnnotations.Schema;
using Volo.Abp.Domain.Entities.Auditing;

namespace MOPS.SmartConcrete.OrderXStations;
public class OrderXStation : AuditedAggregateRoot<Guid>
    {

        public virtual decimal Qtty { get; set; }

        public virtual Guid? OrderId { get; set; }

        [ForeignKey("OrderId")]
        public Order OrderFk { get; set; }

        public virtual Guid? StationId { get; set; }

        [ForeignKey("StationId")]
        public Station StationFk { get; set; }

    }
