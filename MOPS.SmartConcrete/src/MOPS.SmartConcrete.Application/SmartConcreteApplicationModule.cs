using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MOPS.SmartConcrete.Mailbox;
using MOPS.SmartConcrete.Supply;
using Volo.Abp;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.PermissionManagement;
using Volo.Abp.SettingManagement;
using Volo.Abp.Account;
using Volo.Abp.Identity;
using Volo.Abp.AutoMapper;
using Volo.Abp.FeatureManagement;
using Volo.Abp.Modularity;
using Volo.Abp.TenantManagement;

namespace MOPS.SmartConcrete;

[DependsOn(
    typeof(SmartConcreteDomainModule),
    typeof(SmartConcreteApplicationContractsModule),
    typeof(AbpPermissionManagementApplicationModule),
    typeof(AbpFeatureManagementApplicationModule),
    typeof(AbpIdentityApplicationModule),
    typeof(AbpAccountApplicationModule),
    typeof(AbpTenantManagementApplicationModule),
    typeof(AbpSettingManagementApplicationModule),
    typeof(AbpBackgroundWorkersModule)
    )]
public class SmartConcreteApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpAutoMapperOptions>(options =>
        {
            options.AddMaps<SmartConcreteApplicationModule>();
        });
    }

    // workerul pentru inbox (Mailbox:WorkerEnabled)
    public override async Task OnApplicationInitializationAsync(ApplicationInitializationContext context)
    {
        var configuration = context.ServiceProvider.GetRequiredService<IConfiguration>();
        if (configuration.GetValue("Mailbox:WorkerEnabled", true))
        {
            await context.AddBackgroundWorkerAsync<InboxProcessingWorker>();
        }
        // workerul de aprovizionare (Supply:WorkerEnabled)
        if (configuration.GetValue("Supply:WorkerEnabled", true))
        {
            await context.AddBackgroundWorkerAsync<SupplyPlanningWorker>();
        }
    }
}
