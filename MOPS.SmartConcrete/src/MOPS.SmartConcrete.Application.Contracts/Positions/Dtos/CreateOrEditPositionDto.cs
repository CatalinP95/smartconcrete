using System;
using Volo.Abp.Application.Dtos;
using System.ComponentModel.DataAnnotations;

namespace MOPS.SmartConcrete.Positions.Dtos
{
    public class CreateOrEditPositionDto 
    {
        public Guid? Id { get; set; }
        public string Name { get; set; }

    }
}