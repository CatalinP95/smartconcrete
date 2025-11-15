using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MOPS.SmartConcrete.Data;
using Volo.Abp.DependencyInjection;

namespace MOPS.SmartConcrete.EntityFrameworkCore;

public class EntityFrameworkCoreSmartConcreteDbSchemaMigrator
    : ISmartConcreteDbSchemaMigrator, ITransientDependency
{
    private readonly IServiceProvider _serviceProvider;

    public EntityFrameworkCoreSmartConcreteDbSchemaMigrator(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public async Task MigrateAsync()
    {
        /* We intentionally resolving the SmartConcreteDbContext
         * from IServiceProvider (instead of directly injecting it)
         * to properly get the connection string of the current tenant in the
         * current scope.
         */

        await _serviceProvider
            .GetRequiredService<SmartConcreteDbContext>()
            .Database
            .MigrateAsync();
    }
}
