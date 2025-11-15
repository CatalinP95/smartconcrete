using Microsoft.Extensions.Localization;
using MOPS.SmartConcrete.Localization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Ui.Branding;

namespace MOPS.SmartConcrete;

[Dependency(ReplaceServices = true)]
public class SmartConcreteBrandingProvider : DefaultBrandingProvider
{
    private IStringLocalizer<SmartConcreteResource> _localizer;

    public SmartConcreteBrandingProvider(IStringLocalizer<SmartConcreteResource> localizer)
    {
        _localizer = localizer;
    }

    public override string AppName => _localizer["AppName"];
}
