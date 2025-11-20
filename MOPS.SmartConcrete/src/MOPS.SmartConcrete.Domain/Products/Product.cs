
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Volo.Abp.Domain.Entities.Auditing;

namespace MOPS.SmartConcrete.Products;
public class Product : AuditedAggregateRoot<Guid>
{

    public virtual string Name { get; set; }

    public virtual string? Code { get; set; }
        
    public virtual string? Description { get; set; }

    public virtual string Class { get; set; }

    public virtual bool IsActive { get; set; }

    public virtual Guid? ItemTypeId { get; set; }

    //[ForeignKey("ItemTypeId")]
    //public ItemTypes.ItemType ItemTypeFk { get; set; }

    public virtual Guid? MeasuringUnitId { get; set; }

    //[ForeignKey("MeasuringUnitId")]
    //public MeasuringUnits.MeasuringUnit MeasuringUnitFk { get; set; }

}