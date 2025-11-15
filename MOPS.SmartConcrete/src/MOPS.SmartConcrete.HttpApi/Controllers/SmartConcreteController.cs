using MOPS.SmartConcrete.Localization;
using Volo.Abp.AspNetCore.Mvc;

namespace MOPS.SmartConcrete.Controllers;

/* Inherit your controllers from this class.
 */
public abstract class SmartConcreteController : AbpControllerBase
{
    protected SmartConcreteController()
    {
        LocalizationResource = typeof(SmartConcreteResource);
    }
}
