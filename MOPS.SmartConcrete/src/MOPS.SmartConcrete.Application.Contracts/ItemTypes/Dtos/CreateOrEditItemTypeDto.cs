using System;
using Volo.Abp.Application.Dtos;
using System.ComponentModel.DataAnnotations;

namespace MOPS.SmartConcrete.ItemTypes.Dtos
{
    public class CreateOrEditItemTypeDto 
    {
        public Guid? Id { get; set; }
        public string Code { get; set; }

        public string Name { get; set; }

    }
}