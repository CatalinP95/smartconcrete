using System;
using System.Collections.Generic;
using MOPS.SmartConcrete.Mailbox.Dtos;
using MOPS.SmartConcrete.Supply.Dtos;
using Volo.Abp.DependencyInjection;

namespace MOPS.SmartConcrete.Supply
{
    // ultima rulare, afișată în ecran
    public class SupplyRuntimeStatus : ISingletonDependency
    {
        public DateTime? LastRunAt { get; set; }
        public string? LastTrigger { get; set; }
        public string? LastError { get; set; }
        public string? Mode { get; set; }
        public string? FallbackReason { get; set; }
        public int LastCreated { get; set; }
        public int LastAutoSent { get; set; }
        public List<MaterialProjectionDto> Projections { get; set; } = new();
        public List<TraceStepDto> Trace { get; set; } = new();
    }
}
