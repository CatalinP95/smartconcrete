using Xunit;

namespace MOPS.SmartConcrete.EntityFrameworkCore;

[CollectionDefinition(SmartConcreteTestConsts.CollectionDefinitionName)]
public class SmartConcreteEntityFrameworkCoreCollection : ICollectionFixture<SmartConcreteEntityFrameworkCoreFixture>
{

}
