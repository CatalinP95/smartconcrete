

using System;
using System.ComponentModel.DataAnnotations.Schema;
using Volo.Abp.Domain.Entities.Auditing;

namespace MOPS.SmartConcrete.Mentions;


public class Mention : AuditedAggregateRoot<Guid>
{

    public virtual string Text { get; set; }

    public virtual DateTime Date { get; set; }

    public virtual Guid? StationId { get; set; }

    [ForeignKey("StationId")]
    public Stations.Station StationFk { get; set; }

}