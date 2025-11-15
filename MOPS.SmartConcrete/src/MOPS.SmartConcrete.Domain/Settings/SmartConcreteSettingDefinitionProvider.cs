using Volo.Abp.Settings;

namespace MOPS.SmartConcrete.Settings;

public class SmartConcreteSettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        //Define your own settings here. Example:
        //context.Add(new SettingDefinition(SmartConcreteSettings.MySetting1));
    }
}
