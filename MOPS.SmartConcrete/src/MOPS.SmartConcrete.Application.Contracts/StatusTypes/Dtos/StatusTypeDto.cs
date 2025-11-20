using System;
using Volo.Abp.Application.Dtos;

namespace MOPS.SmartConcrete.StatusTypes.Dtos
{
    public class StatusTypeDto 
    {
        public Guid? Id { get; set; }
        public string Name { get; set; }

        public string Code { get; set; }

    }
}