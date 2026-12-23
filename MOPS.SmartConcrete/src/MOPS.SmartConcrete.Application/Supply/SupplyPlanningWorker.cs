using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Threading;

namespace MOPS.SmartConcrete.Supply
{
    // rulează periodic și după fiecare modificare aplicată (din InboxProcessor)
    public class SupplyPlanningWorker : AsyncPeriodicBackgroundWorkerBase
    {
        public SupplyPlanningWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory, IConfiguration configuration)
            : base(timer, serviceScopeFactory)
        {
            Timer.Period = Math.Max(15, configuration.GetValue("Supply:PollSeconds", 60)) * 1000;
        }

        protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
        {
            var planner = workerContext.ServiceProvider.GetRequiredService<SupplyPlanner>();
            await planner.RunAsync("periodic", workerContext.CancellationToken);
        }
    }
}
