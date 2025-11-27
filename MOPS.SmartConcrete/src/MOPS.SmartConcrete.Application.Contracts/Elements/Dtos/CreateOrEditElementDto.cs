using System;
using Volo.Abp.Application.Dtos;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using MOPS.SmartConcrete.ElementXProduct.Dtos;

namespace MOPS.SmartConcrete.Elements.Dtos
{

    public class CreateOrEditElementDto 
    {
        public Guid? Id { get; set; }
        public string Name { get; set; }

        public bool IsActive { get; set; }

        public List<CreateOrEditElementXProductDto>? createOrEditElementXProductDtos { get; set; }

    }
}