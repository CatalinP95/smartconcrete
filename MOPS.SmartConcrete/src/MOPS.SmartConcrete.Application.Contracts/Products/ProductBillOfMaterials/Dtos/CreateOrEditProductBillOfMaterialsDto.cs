

using System;
using Volo.Abp.Application.Dtos;

namespace MOPS.SmartConcrete.Products.Dtos
{
    public class CreateOrEditProductBillOfMaterialsDto 
    {
        public Guid? Id { get; set; }
        public virtual Guid ToProduceId { get; set; }

        public virtual Guid ToConsumeId { get; set; }

        public virtual decimal Qtty { get; set; }

        public virtual string Code { get; set; }

        public virtual string Description { get; set; }

        public virtual string Class { get; set; }
    }
}
