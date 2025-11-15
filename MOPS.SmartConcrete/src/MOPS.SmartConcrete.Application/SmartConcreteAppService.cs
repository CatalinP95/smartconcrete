using MOPS.SmartConcrete.Localization;
using Volo.Abp.Application.Services;

namespace MOPS.SmartConcrete;

/* Inherit your application services from this class.
 */
public abstract class SmartConcreteAppService : ApplicationService
{
    protected SmartConcreteAppService()
    {
        LocalizationResource = typeof(SmartConcreteResource);
    }
}
