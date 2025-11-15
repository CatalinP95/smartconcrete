using Volo.Abp.Modularity;

namespace MOPS.SmartConcrete;

public abstract class SmartConcreteApplicationTestBase<TStartupModule> : SmartConcreteTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{

}
