using System;
using Volo.Abp.Application.Dtos;

namespace MOPS.SmartConcrete.Products.Dtos

{
    public class ProductBillOfMaterialsDto :AuditedEntityDto<Guid>
    {
        public virtual Guid ToProduceId { get; set; }

        public virtual Guid ToConsumeId { get; set; }

        public virtual Guid? MeasuringUnitId { get; set; }

        public virtual decimal Qtty { get; set; }

    }
}
