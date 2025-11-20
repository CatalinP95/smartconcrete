using System;
using Volo.Abp.Application.Dtos;

namespace MOPS.SmartConcrete.ItemTypes.Dtos
{
    public class ItemTypeDto 
    {
        public Guid? Id { get; set; }
        public string Code { get; set; }

        public string Name { get; set; }

    }
}