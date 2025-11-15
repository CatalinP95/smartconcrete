using Volo.Abp.Modularity;

namespace MOPS.SmartConcrete;

[DependsOn(
    typeof(SmartConcreteDomainModule),
    typeof(SmartConcreteTestBaseModule)
)]
public class SmartConcreteDomainTestModule : AbpModule
{

}
