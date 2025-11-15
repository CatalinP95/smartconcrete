using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;

using MOPS.SmartConcrete.ClientTypes.Dtos;
using Volo.Abp.Application.Services;

namespace MOPS.SmartConcrete.ClientTypes
{
    public interface IClientTypesAppService : IApplicationService
    {
        Task<PagedResultDto<GetClientTypeForViewDto>> GetAll();

        Task<GetClientTypeForEditOutput> GetClientTypeForEdit(Guid Id);

        Task CreateOrEdit(CreateOrEditClientTypeDto input);

        Task DeleteAsync(Guid Id);

    }
}