using System;
using Volo.Abp.Application.Dtos;
using System.ComponentModel.DataAnnotations;

namespace MOPS.SmartConcrete.StatusTypes.Dtos
{
    public class CreateOrEditStatusTypeDto 
    {
        public Guid? Id { get; set; }
        public string Name { get; set; }

        public string Code { get; set; }

    }
}