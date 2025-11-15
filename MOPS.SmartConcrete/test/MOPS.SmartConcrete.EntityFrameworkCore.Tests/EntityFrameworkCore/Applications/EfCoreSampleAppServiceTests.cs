using MOPS.SmartConcrete.Samples;
using Xunit;

namespace MOPS.SmartConcrete.EntityFrameworkCore.Applications;

[Collection(SmartConcreteTestConsts.CollectionDefinitionName)]
public class EfCoreSampleAppServiceTests : SampleAppServiceTests<SmartConcreteEntityFrameworkCoreTestModule>
{

}
