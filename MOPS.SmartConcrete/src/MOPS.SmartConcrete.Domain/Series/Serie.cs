using System;
using System.ComponentModel.DataAnnotations.Schema;
using Volo.Abp.Domain.Entities.Auditing;

namespace MOPS.SmartConcrete.Series;
public class Serie : AuditedAggregateRoot<Guid>
{

        public virtual string Code { get; set; }

        public virtual DateTime From { get; set; }

        public virtual DateTime To { get; set; }

        public virtual Guid? StationId { get; set; }

        [ForeignKey("StationId")]
        public Stations.Station StationFk { get; set; }

    
}