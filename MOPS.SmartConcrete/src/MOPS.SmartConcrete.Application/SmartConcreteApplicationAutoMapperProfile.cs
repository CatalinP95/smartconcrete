using AutoMapper;
using MOPS.SmartConcrete.ClientXCodes.Dtos;
using MOPS.SmartConcrete.ClientXCodes;
using MOPS.SmartConcrete.Elements.Dtos;
using MOPS.SmartConcrete.ClientAttachs.Dtos;
using MOPS.SmartConcrete.ClientLists.Dtos;
using MOPS.SmartConcrete.ClientLists;
using MOPS.SmartConcrete.ContactLists.Dtos;
using MOPS.SmartConcrete.Addresses.Dtos;
using MOPS.SmartConcrete.ClientTypes.Dtos;
using MOPS.SmartConcrete.ClientTypes;
using MOPS.SmartConcrete.NomenclatureCities.Dtos;
using MOPS.SmartConcrete.NomenclatureCities;
using MOPS.SmartConcrete.NomenclatureDistricts.Dtos;
using MOPS.SmartConcrete.NomenclatureDistricts;
using MOPS.SmartConcrete.Partners.Dtos;
using MOPS.SmartConcrete.Partners;
using MOPS.SmartConcrete.Stations.Dtos;
using MOPS.SmartConcrete.Stations;
using MOPS.SmartConcrete.Products.Dtos;
using MOPS.SmartConcrete.Products;
using MOPS.SmartConcrete.Cars;
using MOPS.SmartConcrete.Positions.Dtos;
using MOPS.SmartConcrete.Positions;
using MOPS.SmartConcrete.Drivers.Dtos;
using MOPS.SmartConcrete.Drivers;
using MOPS.SmartConcrete.Deliveries.Dtos;
using MOPS.SmartConcrete.Deliveries;
using MOPS.SmartConcrete.Departments.Dtos;
using MOPS.SmartConcrete.Departments;
using MOPS.SmartConcrete.ItemTypes.Dtos;
using MOPS.SmartConcrete.ItemTypes;
using MOPS.SmartConcrete.MeasuringUnits.Dtos;
using MOPS.SmartConcrete.MeasuringUnits;
using MOPS.SmartConcrete.Mentions.Dtos;
using MOPS.SmartConcrete.Mentions;
using MOPS.SmartConcrete.Orders.Dtos;
using MOPS.SmartConcrete.Orders;
using MOPS.SmartConcrete.OrderXStations.Dtos;
using MOPS.SmartConcrete.OrderXStations;
using MOPS.SmartConcrete.Series.Dtos;
using MOPS.SmartConcrete.Series;
using MOPS.SmartConcrete.Statuses.Dtos;
using MOPS.SmartConcrete.Statuses;
using MOPS.SmartConcrete.StatusTypes.Dtos;
using MOPS.SmartConcrete.StatusTypes;
using MOPS.SmartConcrete.ElementXProduct.Dtos;

namespace MOPS.SmartConcrete;

public class SmartConcreteApplicationAutoMapperProfile : Profile
{
    public SmartConcreteApplicationAutoMapperProfile()
    {
        /* You can configure your AutoMapper mapping configuration here.
         * Alternatively, you can split your mapping configurations
         * into multiple profile classes for a better organization. */
        CreateMap<PredictionByItem, PredictionNextWeek>().ReverseMap();
        CreateMap<ElementXProduct.ElementXProduct, ElementXProductDto>().ReverseMap();
        CreateMap<CreateOrEditElementXProductDto, ElementXProduct.ElementXProduct>().ReverseMap();

        CreateMap<Car, CarDto>().ReverseMap();
        CreateMap<CreateUpdateCarDto, Car>().ReverseMap();

        CreateMap<MeasuringUnitDto, MeasuringUnit>().ReverseMap();
        CreateMap<CreateOrEditItemTypeDto, ItemType>().ReverseMap();

        CreateMap<ItemTypeDto, ItemType>().ReverseMap();
        CreateMap<CreateOrEditMentionDto, Mention>().ReverseMap();

        CreateMap<MentionDto, Mention>().ReverseMap();

        CreateMap<CreateOrEditStatusTypeDto, StatusType>().ReverseMap();
        CreateMap<StatusTypeDto, StatusType>().ReverseMap();

        CreateMap<CreateOrEditElementDto, Elements.Element>().ReverseMap();
        CreateMap<ElementDto, Elements.Element>().ReverseMap();

        CreateMap<CreateOrEditClientXCodeDto, ClientXCode>().ReverseMap();
        CreateMap<ClientXCodeDto, ClientXCode>().ReverseMap();

        CreateMap<CreateOrEditSerieDto, Serie>().ReverseMap();
        CreateMap<SerieDto, Serie>().ReverseMap();

        CreateMap<ContactListDto, ContactLists.ContactList>().ReverseMap();
        CreateMap<CreateOrEditClientAttachDto, ClientAttachs.ClientAttachs>().ReverseMap();

        CreateMap<ClientAttachDto, ClientAttachs.ClientAttachs>().ReverseMap();
        CreateMap<CreateOrEditClientListDto, ClientList>().ReverseMap();

        CreateMap<ClientListDto, ClientList>().ReverseMap();

        CreateMap<CreateOrEditDepartmentDto, Department>().ReverseMap();
        CreateMap<DepartmentDto, Department>().ReverseMap();

        CreateMap<CreateOrEditClientTypeDto, ClientType>().ReverseMap();
        CreateMap<ClientTypeDto, ClientType>().ReverseMap();
        CreateMap<CreateOrEditPartnerDto, Partner>().ReverseMap();
        CreateMap<PartnerDto, Partner>().ReverseMap();
        CreateMap<CreateOrEditAddressDto, Address.Address>().ReverseMap();
        CreateMap<AddressDto, Address.Address>().ReverseMap();
        CreateMap<CreateOrEditNomenclatureCityDto, NomenclatureCity>().ReverseMap();
        CreateMap<NomenclatureCityDto, NomenclatureCity>().ReverseMap();
        CreateMap<CreateOrEditNomenclatureDistrictDto, NomenclatureDistrict>().ReverseMap();
        CreateMap<NomenclatureDistrictDto, NomenclatureDistrict>().ReverseMap();

        CreateMap<CreateOrEditStatusDto, Status>().ReverseMap();
        CreateMap<StatusDto, Status>().ReverseMap();

        CreateMap<CreateOrEditPositionDto, Position>().ReverseMap();
        CreateMap<PositionDto, Position>().ReverseMap();
        CreateMap<CreateOrEditStationDto, Station>().ReverseMap();
        CreateMap<StationDto, Station>().ReverseMap();
        CreateMap<CreateOrEditDriverDto, Driver>().ReverseMap();
        CreateMap<DriverDto, Driver>().ReverseMap();
        CreateMap<CarDto, Car>().ReverseMap();
        CreateMap<CreateOrEditProductDto, Product>().ReverseMap();
        CreateMap<ProductDto, Product>().ReverseMap();
        CreateMap<CreateOrEditProductBillOfMaterialsDto, ProductBillOfMaterials.ProductBillOfMaterial>().ReverseMap();
        CreateMap<ProductBillOfMaterialsDto, ProductBillOfMaterials.ProductBillOfMaterial>().ReverseMap();
        CreateMap<MeasuringUnitDto, MeasuringUnit>().ReverseMap();
        CreateMap<MeasuringUnit, CreateOrEditMeasuringUnitDto>().ReverseMap();

        CreateMap<OrderDto, Order>().ReverseMap();
        CreateMap<Order, CreateOrEditOrderDto>().ReverseMap();

        CreateMap<DeliveryDto, Delivery>().ReverseMap();
        CreateMap<Delivery, CreateOrEditDeliveryDto>().ReverseMap();

        CreateMap<OrderXStationDto, OrderXStation>().ReverseMap();
        CreateMap<OrderXStation, CreateOrEditOrderXStationDto>().ReverseMap();
    }
}
