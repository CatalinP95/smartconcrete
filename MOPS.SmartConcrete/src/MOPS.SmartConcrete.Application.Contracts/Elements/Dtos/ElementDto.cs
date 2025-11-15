using System;
using Volo.Abp.Application.Dtos;

namespace MOPS.SmartConcrete.Elements.Dtos
{

    public class ElementDto 
    {
        public Guid? Id { get; set; }
        public string Name { get; set; }

        public bool IsActive { get; set; }

    }
}