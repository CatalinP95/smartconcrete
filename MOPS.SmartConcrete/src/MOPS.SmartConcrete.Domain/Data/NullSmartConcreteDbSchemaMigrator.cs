using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;

namespace MOPS.SmartConcrete.Data;

/* This is used if database provider does't define
 * ISmartConcreteDbSchemaMigrator implementation.
 */
public class NullSmartConcreteDbSchemaMigrator : ISmartConcreteDbSchemaMigrator, ITransientDependency
{
    public Task MigrateAsync()
    {
        return Task.CompletedTask;
    }
}
