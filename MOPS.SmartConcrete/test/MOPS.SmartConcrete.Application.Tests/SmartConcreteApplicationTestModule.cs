using Volo.Abp.Modularity;

namespace MOPS.SmartConcrete;

[DependsOn(
    typeof(SmartConcreteApplicationModule),
    typeof(SmartConcreteDomainTestModule)
)]
public class SmartConcreteApplicationTestModule : AbpModule
{

}
