using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;

using MOPS.SmartConcrete.Statuses.Dtos;
using Volo.Abp.Application.Services;
using System.Collections.Generic;

namespace MOPS.SmartConcrete.Statuses
{
    public interface IStatusesAppService : IApplicationService
    {
        Task<PagedResultDto<GetStatusForViewDto>> GetAll();

        Task<GetStatusForViewDto> GetStatusForView(Guid Id);

        Task<GetStatusForEditOutput> GetStatusForEdit(Guid Id);

        Task CreateOrEdit(CreateOrEditStatusDto input);

        Task DeleteAsync(Guid Id);



        Task<List<StatusStatusTypeLookupTableDto>> GetAllStatusTypeForTableDropdown();

    }
}