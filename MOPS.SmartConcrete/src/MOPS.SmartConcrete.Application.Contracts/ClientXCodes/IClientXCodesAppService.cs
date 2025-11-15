using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using System.Collections.Generic;
using MOPS.SmartConcrete.ClientXCodes.Dtos;
using Volo.Abp.Application.Services;

namespace MOPS.SmartConcrete.ClientXCodes
{
    public interface IClientXCodesAppService : IApplicationService
    {
        Task<PagedResultDto<GetClientXCodeForViewDto>> GetAll();

        Task<GetClientXCodeForEditOutput> GetClientXCodeForEdit(Guid Id);

        Task CreateOrEdit(CreateOrEditClientXCodeDto input);

        Task DeleteAsync(Guid Id);

        Task<List<ClientXCodeClientListLookupTableDto>> GetAllClientListForTableDropdown();

        Task<List<ClientXCodeProductLookupTableDto>> GetAllProductForTableDropdown();

    }
}