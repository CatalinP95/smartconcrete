using MOPS.SmartConcrete.Samples;
using Xunit;

namespace MOPS.SmartConcrete.EntityFrameworkCore.Domains;

[Collection(SmartConcreteTestConsts.CollectionDefinitionName)]
public class EfCoreSampleDomainTests : SampleDomainTests<SmartConcreteEntityFrameworkCoreTestModule>
{

}
