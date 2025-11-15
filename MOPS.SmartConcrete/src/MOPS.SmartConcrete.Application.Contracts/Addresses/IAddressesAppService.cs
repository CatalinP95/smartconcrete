using System;
using System.Threading.Tasks;
using System.Collections.Generic;
using MOPS.SmartConcrete.Addresses.Dtos;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace MOPS.SmartConcrete.Addresses
{
    public interface IAddressesAppService : IApplicationService
    {
        Task<PagedResultDto<GetAddressForViewDto>> GetAll();

        Task<GetAddressForViewDto> GetAddressForView(Guid Id);

        Task<GetAddressForEditOutput> GetAddressForEdit(Guid Id);

        Task CreateOrEdit(CreateOrEditAddressDto input);

        Task DeleteAsync(Guid Id);

        Task<List<AddressClientListLookupTableDto>> GetAllClientListForTableDropdown();

    }
}