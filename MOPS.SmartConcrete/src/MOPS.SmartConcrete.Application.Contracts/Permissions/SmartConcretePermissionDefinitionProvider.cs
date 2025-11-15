using MOPS.SmartConcrete.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;
using Volo.Abp.MultiTenancy;

namespace MOPS.SmartConcrete.Permissions;

public class SmartConcretePermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var myGroup = context.AddGroup(SmartConcretePermissions.GroupName);

        //Define your own permissions here. Example:
        //myGroup.AddPermission(SmartConcretePermissions.MyPermission1, L("Permission:MyPermission1"));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<SmartConcreteResource>(name);
    }
}
