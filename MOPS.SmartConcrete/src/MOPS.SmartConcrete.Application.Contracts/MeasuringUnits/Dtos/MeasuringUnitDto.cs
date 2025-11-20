
using System;
using Volo.Abp.Application.Dtos;
namespace MOPS.SmartConcrete.MeasuringUnits.Dtos
{
    public class MeasuringUnitDto 
    {
        public Guid? Id { get; set; }
        public string Code { get; set; }

        public string Name { get; set; }

    }
}