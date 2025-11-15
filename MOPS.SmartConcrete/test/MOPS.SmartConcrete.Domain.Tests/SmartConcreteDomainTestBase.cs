using Volo.Abp.Modularity;

namespace MOPS.SmartConcrete;

/* Inherit from this class for your domain layer tests. */
public abstract class SmartConcreteDomainTestBase<TStartupModule> : SmartConcreteTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{

}
