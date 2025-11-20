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

namespace MOPS.SmartConcrete;

public class SmartConcreteApplicationAutoMapperProfile : Profile
{
    public SmartConcreteApplicationAutoMapperProfile()
    {
        /* You can configure your AutoMapper mapping configuration here.
         * Alternatively, you can split your mapping configurations
         * into multiple profile classes for a better organization. */
        CreateMap<CreateOrEditElementDto, Elements.Element>().ReverseMap();
        CreateMap<ElementDto, Elements.Element>().ReverseMap();
        CreateMap<CreateOrEditClientXCodeDto, ClientXCode>().ReverseMap();
        CreateMap<ClientXCodeDto, ClientXCode>().ReverseMap();
        CreateMap<ContactListDto, ContactLists.ContactList>().ReverseMap();
        CreateMap<CreateOrEditClientAttachDto, ClientAttachs.ClientAttachs>().ReverseMap();
        CreateMap<ClientAttachDto, ClientAttachs.ClientAttachs>().ReverseMap();
        CreateMap<CreateOrEditClientListDto, ClientList>().ReverseMap();
        CreateMap<ClientListDto, ClientList>().ReverseMap();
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
        CreateMap<CreateOrEditStationDto, Station>().ReverseMap();
        CreateMap<StationDto, Station>().ReverseMap();
        CreateMap<CreateOrEditProductDto, Product>().ReverseMap();
        CreateMap<ProductDto, Product>().ReverseMap();

        CreateMap<Car, CarDto>().ReverseMap();
        CreateMap<CreateUpdateCarDto, Car>().ReverseMap();
        CreateMap<CarDto, Car>().ReverseMap();

        CreateMap<CreateOrEditPositionDto, Position>().ReverseMap();
        CreateMap<PositionDto, Position>().ReverseMap();

        CreateMap<CreateOrEditDriverDto, Driver>().ReverseMap();
        CreateMap<DriverDto, Driver>().ReverseMap();
    }
}
