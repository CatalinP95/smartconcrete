using System.Threading.Tasks;

namespace MOPS.SmartConcrete.Data;

public interface ISmartConcreteDbSchemaMigrator
{
    Task MigrateAsync();
}
