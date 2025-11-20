using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;

using MOPS.SmartConcrete.StatusTypes.Dtos;
using Volo.Abp.Application.Services;

namespace MOPS.SmartConcrete.StatusTypes
{
    public interface IStatusTypesAppService : IApplicationService
    {
        Task<PagedResultDto<GetStatusTypeForViewDto>> GetAll();

        Task<GetStatusTypeForEditOutput> GetStatusTypeForEdit(Guid Id);

        Task CreateOrEdit(CreateOrEditStatusTypeDto input);

        Task DeleteAsync(Guid Id);

    }
}