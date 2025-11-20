using System;
using Volo.Abp.Application.Dtos;

namespace MOPS.SmartConcrete.MeasuringUnits.Dtos
{
    public class CreateOrEditMeasuringUnitDto 
    {
        public Guid? Id { get; set; }
        public string Code { get; set; }

        public string Name { get; set; }

    }
}