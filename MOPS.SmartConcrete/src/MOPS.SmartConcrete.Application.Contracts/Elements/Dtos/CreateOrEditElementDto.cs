using System;
using Volo.Abp.Application.Dtos;
using System.ComponentModel.DataAnnotations;

namespace MOPS.SmartConcrete.Elements.Dtos
{

    public class CreateOrEditElementDto 
    {
        public Guid? Id { get; set; }
        public string Name { get; set; }

        public bool IsActive { get; set; }

    }
}