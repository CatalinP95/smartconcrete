using System;
using Volo.Abp.DependencyInjection;

namespace MOPS.SmartConcrete.Mailbox
{
    // starea workerului, afișată în ecran
    public class MailboxRuntimeStatus : ISingletonDependency
    {
        public DateTime? LastRunAt { get; set; }
        public DateTime? LastProcessedAt { get; set; }
        public string? LastError { get; set; }
        public int ProcessedTotal { get; set; }
    }
}
