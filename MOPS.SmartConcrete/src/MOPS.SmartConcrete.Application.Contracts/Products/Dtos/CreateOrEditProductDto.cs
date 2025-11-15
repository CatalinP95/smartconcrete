using System;
using Volo.Abp.Application.Dtos;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using MOPS.SmartConcrete.Products.Dtos;

namespace MOPS.SmartConcrete.Products.Dtos
{
    public class CreateOrEditProductDto 
    {
        public Guid? Id { get; set; }
        public string Name { get; set; }

        public string? Code { get; set; }

        public string? Description { get; set; }

        public string Class { get; set; }

        public bool IsActive { get; set; }

        public Guid? ItemTypeId { get; set; }

        public Guid? MeasuringUnitId { get; set; }

        public List<CreateOrEditProductBillOfMaterialsDto>? ProductBillOfMaterials { get; set; }

    }
}