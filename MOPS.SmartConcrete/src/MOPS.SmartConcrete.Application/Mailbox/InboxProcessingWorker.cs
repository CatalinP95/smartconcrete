using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Threading;

namespace MOPS.SmartConcrete.Mailbox
{
    // worker: ia mesajele noi și le dă agenților
    public class InboxProcessingWorker : AsyncPeriodicBackgroundWorkerBase
    {
        public InboxProcessingWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory, IConfiguration configuration)
            : base(timer, serviceScopeFactory)
        {
            Timer.Period = Math.Max(2, configuration.GetValue("Mailbox:PollSeconds", 5)) * 1000;
        }

        protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
        {
            var processor = workerContext.ServiceProvider.GetRequiredService<InboxProcessor>();
            await processor.ProcessPendingAsync(workerContext.CancellationToken);
        }
    }
}
