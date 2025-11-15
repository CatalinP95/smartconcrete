using MOPS.SmartConcrete.EntityFrameworkCore;
using Volo.Abp.Autofac;
using Volo.Abp.Modularity;

namespace MOPS.SmartConcrete.DbMigrator;

[DependsOn(
    typeof(AbpAutofacModule),
    typeof(SmartConcreteEntityFrameworkCoreModule),
    typeof(SmartConcreteApplicationContractsModule)
)]
public class SmartConcreteDbMigratorModule : AbpModule
{
}
