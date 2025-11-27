
using System;
using System.ComponentModel.DataAnnotations.Schema;
using Volo.Abp.Domain.Entities.Auditing;

namespace MOPS.SmartConcrete.ProductBillOfMaterials;


public class ProductBillOfMaterial : AuditedAggregateRoot<Guid>
{
    public virtual Guid ToProduceId {  get; set; }

    [ForeignKey("ToProduceId")]
    public Products.Product ToProduceFk { get; set; }

    public virtual Guid ToConsumeId { get; set; }

    [ForeignKey("ToConsumeId")]
    public Products.Product ToConsumeFk { get; set; }

    public virtual decimal Qtty { get; set; }


    public virtual Guid? MeasuringUnitId { get; set; }

    [ForeignKey("MeasuringUnitId")]
    public MeasuringUnits.MeasuringUnit MeasuringUnitFk { get; set; }
}
