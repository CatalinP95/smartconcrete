using System;
using Volo.Abp.Application.Dtos;

namespace MOPS.SmartConcrete.Stations.Dtos
{
    public class StationDto 
    {
        public Guid? Id { get; set; }
        public string Name { get; set; }

        public string Address { get; set; }

        public string Code { get; set; }

    }
}