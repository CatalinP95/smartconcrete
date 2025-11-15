using System;
using System.IO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace MOPS.SmartConcrete.EntityFrameworkCore;

/* This class is needed for EF Core console commands
 * (like Add-Migration and Update-Database commands) */
public class SmartConcreteDbContextFactory : IDesignTimeDbContextFactory<SmartConcreteDbContext>
{
    public SmartConcreteDbContext CreateDbContext(string[] args)
    {
        var configuration = BuildConfiguration();
        
        SmartConcreteEfCoreEntityExtensionMappings.Configure();

        var builder = new DbContextOptionsBuilder<SmartConcreteDbContext>()
            .UseSqlServer(configuration.GetConnectionString("Default"));
        
        return new SmartConcreteDbContext(builder.Options);
    }

    private static IConfigurationRoot BuildConfiguration()
    {
        var builder = new ConfigurationBuilder()
            .SetBasePath(Path.Combine(Directory.GetCurrentDirectory(), "../MOPS.SmartConcrete.DbMigrator/"))
            .AddJsonFile("appsettings.json", optional: false);

        return builder.Build();
    }
}
