using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;

using MOPS.SmartConcrete.Drivers.Dtos;
using Volo.Abp.Application.Services;
using System.Collections.Generic;
using System.Collections.Generic;

namespace MOPS.SmartConcrete.Drivers
{
    public interface IDriversAppService : IApplicationService
    {
        Task<PagedResultDto<GetDriverForViewDto>> GetAll();

        Task<GetDriverForViewDto> GetDriverForView(Guid Id);

        Task<GetDriverForEditOutput> GetDriverForEdit(Guid Id);

        Task CreateOrEdit(CreateOrEditDriverDto input);

        Task DeleteAsync(Guid Id);


        Task<List<DriverPositionLookupTableDto>> GetAllPositionForTableDropdown();

        Task<List<DriverCarLookupTableDto>> GetAllCarForTableDropdown();

    }
}