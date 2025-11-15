using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using System.Collections.Generic;
using Volo.Abp.Application.Services;
using MOPS.SmartConcrete.ClientAttachs.Dtos;

namespace MOPS.SmartConcrete.ClientAttachs
{
    public interface IClientAttachsAppService : IApplicationService
    {
        Task<PagedResultDto<GetClientAttachForViewDto>> GetAll(GetAllClientAttachsInput input);

        Task<GetClientAttachForEditOutput> GetClientAttachForEdit(Guid Id);

        Task CreateOrEdit(CreateOrEditClientAttachDto input);

        Task DeleteAsync(Guid Id);

        Task<List<ClientAttachClientListLookupTableDto>> GetAllClientListForTableDropdown();

        Task RemoveFileFile(Guid input);

    }
}