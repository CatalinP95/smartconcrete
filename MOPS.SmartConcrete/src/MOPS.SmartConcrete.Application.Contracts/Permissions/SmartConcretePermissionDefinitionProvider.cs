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

        var ordersPermission = myGroup.AddPermission(SmartConcretePermissions.Orders.Default, L("Permission:Orders"));
        ordersPermission.AddChild(SmartConcretePermissions.Orders.Create, L("Permission:Orders.Create"));
        ordersPermission.AddChild(SmartConcretePermissions.Orders.Edit, L("Permission:Orders.Edit"));
        ordersPermission.AddChild(SmartConcretePermissions.Orders.Delete, L("Permission:Orders.Delete"));

        var deliveryPermission = myGroup.AddPermission(SmartConcretePermissions.Deliveries.Default, L("Permission:Deliveries"));
        deliveryPermission.AddChild(SmartConcretePermissions.Deliveries.Create, L("Permission:Deliveries.Create"));
        deliveryPermission.AddChild(SmartConcretePermissions.Deliveries.Edit, L("Permission:Deliveries.Edit"));
        deliveryPermission.AddChild(SmartConcretePermissions.Deliveries.Delete, L("Permission:Deliveries.Delete"));

        var orderXStationPermission = myGroup.AddPermission(SmartConcretePermissions.OrderXStations.Default, L("Permission:OrderXStations"));
        orderXStationPermission.AddChild(SmartConcretePermissions.OrderXStations.Create, L("Permission:OrderXStations.Create"));
        orderXStationPermission.AddChild(SmartConcretePermissions.OrderXStations.Edit, L("Permission:OrderXStations.Edit"));
        orderXStationPermission.AddChild(SmartConcretePermissions.OrderXStations.Delete, L("Permission:OrderXStations.Delete"));


        var carsPermission = myGroup.AddPermission(SmartConcretePermissions.Cars.Default, L("Permission:Cars"));
        carsPermission.AddChild(SmartConcretePermissions.Cars.Create, L("Permission:Cars.Create"));
        carsPermission.AddChild(SmartConcretePermissions.Cars.Edit, L("Permission:Cars.Edit"));
        carsPermission.AddChild(SmartConcretePermissions.Cars.Delete, L("Permission:Cars.Delete"));


        // Addresses
        var addressesPermission = myGroup.AddPermission(SmartConcretePermissions.Addresses.Default, L("Permission:Addresses"));
        addressesPermission.AddChild(SmartConcretePermissions.Addresses.Create, L("Permission:Addresses.Create"));
        addressesPermission.AddChild(SmartConcretePermissions.Addresses.Edit, L("Permission:Addresses.Edit"));
        addressesPermission.AddChild(SmartConcretePermissions.Addresses.Delete, L("Permission:Addresses.Delete"));

        // Drivers
        var driversPermission = myGroup.AddPermission(SmartConcretePermissions.Drivers.Default, L("Permission:Drivers"));
        driversPermission.AddChild(SmartConcretePermissions.Drivers.Create, L("Permission:Drivers.Create"));
        driversPermission.AddChild(SmartConcretePermissions.Drivers.Edit, L("Permission:Drivers.Edit"));
        driversPermission.AddChild(SmartConcretePermissions.Drivers.Delete, L("Permission:Drivers.Delete"));

        // ClientAttachs
        var clientAttachsPermission = myGroup.AddPermission(SmartConcretePermissions.ClientAttachs.Default, L("Permission:ClientAttachs"));
        clientAttachsPermission.AddChild(SmartConcretePermissions.ClientAttachs.Create, L("Permission:ClientAttachs.Create"));
        clientAttachsPermission.AddChild(SmartConcretePermissions.ClientAttachs.Edit, L("Permission:ClientAttachs.Edit"));
        clientAttachsPermission.AddChild(SmartConcretePermissions.ClientAttachs.Delete, L("Permission:ClientAttachs.Delete"));

        // ClientLists
        var clientListsPermission = myGroup.AddPermission(SmartConcretePermissions.ClientLists.Default, L("Permission:ClientLists"));
        clientListsPermission.AddChild(SmartConcretePermissions.ClientLists.Create, L("Permission:ClientLists.Create"));
        clientListsPermission.AddChild(SmartConcretePermissions.ClientLists.Edit, L("Permission:ClientLists.Edit"));
        clientListsPermission.AddChild(SmartConcretePermissions.ClientLists.Delete, L("Permission:ClientLists.Delete"));

        // ClientTypes
        var clientTypesPermission = myGroup.AddPermission(SmartConcretePermissions.ClientTypes.Default, L("Permission:ClientTypes"));
        clientTypesPermission.AddChild(SmartConcretePermissions.ClientTypes.Create, L("Permission:ClientTypes.Create"));
        clientTypesPermission.AddChild(SmartConcretePermissions.ClientTypes.Edit, L("Permission:ClientTypes.Edit"));
        clientTypesPermission.AddChild(SmartConcretePermissions.ClientTypes.Delete, L("Permission:ClientTypes.Delete"));

        // ClientXCodes
        var clientXCodesPermission = myGroup.AddPermission(SmartConcretePermissions.ClientXCodes.Default, L("Permission:ClientXCodes"));
        clientXCodesPermission.AddChild(SmartConcretePermissions.ClientXCodes.Create, L("Permission:ClientXCodes.Create"));
        clientXCodesPermission.AddChild(SmartConcretePermissions.ClientXCodes.Edit, L("Permission:ClientXCodes.Edit"));
        clientXCodesPermission.AddChild(SmartConcretePermissions.ClientXCodes.Delete, L("Permission:ClientXCodes.Delete"));

        // ContactLists
        var contactListsPermission = myGroup.AddPermission(SmartConcretePermissions.ContactLists.Default, L("Permission:ContactLists"));
        contactListsPermission.AddChild(SmartConcretePermissions.ContactLists.Create, L("Permission:ContactLists.Create"));
        contactListsPermission.AddChild(SmartConcretePermissions.ContactLists.Edit, L("Permission:ContactLists.Edit"));
        contactListsPermission.AddChild(SmartConcretePermissions.ContactLists.Delete, L("Permission:ContactLists.Delete"));

        // ItemTypes
        var itemTypesPermission = myGroup.AddPermission(SmartConcretePermissions.ItemTypes.Default, L("Permission:ItemTypes"));
        itemTypesPermission.AddChild(SmartConcretePermissions.ItemTypes.Create, L("Permission:ItemTypes.Create"));
        itemTypesPermission.AddChild(SmartConcretePermissions.ItemTypes.Edit, L("Permission:ItemTypes.Edit"));
        itemTypesPermission.AddChild(SmartConcretePermissions.ItemTypes.Delete, L("Permission:ItemTypes.Delete"));

        // MeasuringUnits
        var measuringUnitsPermission = myGroup.AddPermission(SmartConcretePermissions.MeasuringUnits.Default, L("Permission:MeasuringUnits"));
        measuringUnitsPermission.AddChild(SmartConcretePermissions.MeasuringUnits.Create, L("Permission:MeasuringUnits.Create"));
        measuringUnitsPermission.AddChild(SmartConcretePermissions.MeasuringUnits.Edit, L("Permission:MeasuringUnits.Edit"));
        measuringUnitsPermission.AddChild(SmartConcretePermissions.MeasuringUnits.Delete, L("Permission:MeasuringUnits.Delete"));

        // NomenclatureCities
        var nomenclatureCitiesPermission = myGroup.AddPermission(SmartConcretePermissions.NomenclatureCities.Default, L("Permission:NomenclatureCities"));
        nomenclatureCitiesPermission.AddChild(SmartConcretePermissions.NomenclatureCities.Create, L("Permission:NomenclatureCities.Create"));
        nomenclatureCitiesPermission.AddChild(SmartConcretePermissions.NomenclatureCities.Edit, L("Permission:NomenclatureCities.Edit"));
        nomenclatureCitiesPermission.AddChild(SmartConcretePermissions.NomenclatureCities.Delete, L("Permission:NomenclatureCities.Delete"));

        // NomenclatureDistricts
        var nomenclatureDistrictsPermission = myGroup.AddPermission(SmartConcretePermissions.NomenclatureDistricts.Default, L("Permission:NomenclatureDistricts"));
        nomenclatureDistrictsPermission.AddChild(SmartConcretePermissions.NomenclatureDistricts.Create, L("Permission:NomenclatureDistricts.Create"));
        nomenclatureDistrictsPermission.AddChild(SmartConcretePermissions.NomenclatureDistricts.Edit, L("Permission:NomenclatureDistricts.Edit"));
        nomenclatureDistrictsPermission.AddChild(SmartConcretePermissions.NomenclatureDistricts.Delete, L("Permission:NomenclatureDistricts.Delete"));

        // Positions
        var positionsPermission = myGroup.AddPermission(SmartConcretePermissions.Positions.Default, L("Permission:Positions"));
        positionsPermission.AddChild(SmartConcretePermissions.Positions.Create, L("Permission:Positions.Create"));
        positionsPermission.AddChild(SmartConcretePermissions.Positions.Edit, L("Permission:Positions.Edit"));
        positionsPermission.AddChild(SmartConcretePermissions.Positions.Delete, L("Permission:Positions.Delete"));

        // Products
        var productsPermission = myGroup.AddPermission(SmartConcretePermissions.Products.Default, L("Permission:Products"));
        productsPermission.AddChild(SmartConcretePermissions.Products.Create, L("Permission:Products.Create"));
        productsPermission.AddChild(SmartConcretePermissions.Products.Edit, L("Permission:Products.Edit"));
        productsPermission.AddChild(SmartConcretePermissions.Products.Delete, L("Permission:Products.Delete"));

        // Partners
        var partnersPermission = myGroup.AddPermission(SmartConcretePermissions.Partners.Default, L("Permission:Partners"));
        partnersPermission.AddChild(SmartConcretePermissions.Partners.Create, L("Permission:Partners.Create"));
        partnersPermission.AddChild(SmartConcretePermissions.Partners.Edit, L("Permission:Partners.Edit"));
        partnersPermission.AddChild(SmartConcretePermissions.Partners.Delete, L("Permission:Partners.Delete"));

        // ProductBillOfMaterials
        var productBillOfMaterialsPermission = myGroup.AddPermission(SmartConcretePermissions.ProductBillOfMaterials.Default, L("Permission:ProductBillOfMaterials"));
        productBillOfMaterialsPermission.AddChild(SmartConcretePermissions.ProductBillOfMaterials.Create, L("Permission:ProductBillOfMaterials.Create"));
        productBillOfMaterialsPermission.AddChild(SmartConcretePermissions.ProductBillOfMaterials.Edit, L("Permission:ProductBillOfMaterials.Edit"));
        productBillOfMaterialsPermission.AddChild(SmartConcretePermissions.ProductBillOfMaterials.Delete, L("Permission:ProductBillOfMaterials.Delete"));

        // Series
        var seriesPermission = myGroup.AddPermission(SmartConcretePermissions.Series.Default, L("Permission:Series"));
        seriesPermission.AddChild(SmartConcretePermissions.Series.Create, L("Permission:Series.Create"));
        seriesPermission.AddChild(SmartConcretePermissions.Series.Edit, L("Permission:Series.Edit"));
        seriesPermission.AddChild(SmartConcretePermissions.Series.Delete, L("Permission:Series.Delete"));

        // Stations
        var stationsPermission = myGroup.AddPermission(SmartConcretePermissions.Stations.Default, L("Permission:Stations"));
        stationsPermission.AddChild(SmartConcretePermissions.Stations.Create, L("Permission:Stations.Create"));
        stationsPermission.AddChild(SmartConcretePermissions.Stations.Edit, L("Permission:Stations.Edit"));
        stationsPermission.AddChild(SmartConcretePermissions.Stations.Delete, L("Permission:Stations.Delete"));

        // StatusTypes
        var statusTypesPermission = myGroup.AddPermission(SmartConcretePermissions.StatusTypes.Default, L("Permission:StatusTypes"));
        statusTypesPermission.AddChild(SmartConcretePermissions.StatusTypes.Create, L("Permission:StatusTypes.Create"));
        statusTypesPermission.AddChild(SmartConcretePermissions.StatusTypes.Edit, L("Permission:StatusTypes.Edit"));
        statusTypesPermission.AddChild(SmartConcretePermissions.StatusTypes.Delete, L("Permission:StatusTypes.Delete"));

        // Status
        var statusPermission = myGroup.AddPermission(SmartConcretePermissions.Status.Default, L("Permission:Status"));
        statusPermission.AddChild(SmartConcretePermissions.Status.Create, L("Permission:Status.Create"));
        statusPermission.AddChild(SmartConcretePermissions.Status.Edit, L("Permission:Status.Edit"));
        statusPermission.AddChild(SmartConcretePermissions.Status.Delete, L("Permission:Status.Delete"));

        // Mentions
        var MentionsPermission = myGroup.AddPermission(SmartConcretePermissions.Mentions.Default, L("Permission:Mentions"));
        MentionsPermission.AddChild(SmartConcretePermissions.Mentions.Create, L("Permission:Mentions.Create"));
        MentionsPermission.AddChild(SmartConcretePermissions.Mentions.Edit, L("Permission:Mentions.Edit"));
        MentionsPermission.AddChild(SmartConcretePermissions.Mentions.Delete, L("Permission:Mentions.Delete"));

        // Elements
        var ElementsPermission = myGroup.AddPermission(SmartConcretePermissions.Elements.Default, L("Permission:Elements"));
        ElementsPermission.AddChild(SmartConcretePermissions.Elements.Create, L("Permission:Elements.Create"));
        ElementsPermission.AddChild(SmartConcretePermissions.Elements.Edit, L("Permission:Elements.Edit"));
        ElementsPermission.AddChild(SmartConcretePermissions.Elements.Delete, L("Permission:Elements.Delete"));


        // Departments
        var DepartmentsPermission = myGroup.AddPermission(SmartConcretePermissions.Departments.Default, L("Permission:Departments"));
        DepartmentsPermission.AddChild(SmartConcretePermissions.Departments.Create, L("Permission:Departments.Create"));
        DepartmentsPermission.AddChild(SmartConcretePermissions.Departments.Edit, L("Permission:Departments.Edit"));
        DepartmentsPermission.AddChild(SmartConcretePermissions.Departments.Delete, L("Permission:Departments.Delete"));



        //Define your own permissions here. Example:
        //myGroup.AddPermission(SmartConcretePermissions.MyPermission1, L("Permission:MyPermission1"));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<SmartConcreteResource>(name);
    }
}
