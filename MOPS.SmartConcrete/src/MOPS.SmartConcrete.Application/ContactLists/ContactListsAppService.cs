using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using MOPS.SmartConcrete.ContactLists.Dtos;
using MOPS.SmartConcrete.ClientLists;
using MOPS.SmartConcrete.Permissions;

namespace MOPS.SmartConcrete.ContactLists
{
    [Authorize(SmartConcretePermissions.ContactLists.Default)]
    public class ContactListsAppService : ApplicationService, IContactListsAppService
    {
        private readonly IRepository<ContactList, Guid> _contactListRepository;
        private readonly IRepository<ClientList, Guid> _clientListRepository;

        public ContactListsAppService(
            IRepository<ContactList, Guid> contactListRepository,
            IRepository<ClientList, Guid> clientListRepository)
        {
            _contactListRepository = contactListRepository;
            _clientListRepository = clientListRepository;
        }

        public Task CreateOrEdit(CreateOrEditContactListDto input)
        {
            throw new NotImplementedException();
        }

        public Task DeleteAsync(Guid Id)
        {
            throw new NotImplementedException();
        }

        public Task<PagedResultDto<GetContactListForViewDto>> GetAll()
        {
            throw new NotImplementedException();
        }

        public Task<List<ContactListClientListLookupTableDto>> GetAllClientListForTableDropdown()
        {
            throw new NotImplementedException();
        }

        public Task<GetContactListForEditOutput> GetContactListForEdit(Guid Id)
        {
            throw new NotImplementedException();
        }
    }
}
