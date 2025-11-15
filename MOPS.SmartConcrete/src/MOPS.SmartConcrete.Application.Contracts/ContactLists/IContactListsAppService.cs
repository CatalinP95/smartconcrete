using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;

using MOPS.SmartConcrete.ContactLists.Dtos;
using System.Collections.Generic;
using Volo.Abp.Application.Services;

namespace MOPS.SmartConcrete.ContactLists
{
    public interface IContactListsAppService : IApplicationService
    {
        Task<PagedResultDto<GetContactListForViewDto>> GetAll();

        Task<GetContactListForEditOutput> GetContactListForEdit(Guid Id);

        Task CreateOrEdit(CreateOrEditContactListDto input);

        Task DeleteAsync(Guid Id);

        Task<List<ContactListClientListLookupTableDto>> GetAllClientListForTableDropdown();

    }
}