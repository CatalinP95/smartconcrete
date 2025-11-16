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

        public async Task<PagedResultDto<GetContactListForViewDto>> GetAll()
        {
            var query = await _contactListRepository.WithDetailsAsync(x => x.AddressesFk);



            // Total count
            var totalCount = await AsyncExecuter.CountAsync(query);

           
            // Executăm query-ul
            var contactListItems = await AsyncExecuter.ToListAsync(query);

            // Mapăm la DTO
            var dtos = new List<GetContactListForViewDto>();

            foreach (var item in contactListItems)
            {
                string clientDisplay = string.Empty;

                // Dacă ai o relație prin AddressesFk la ClientList, atunci poți face:
                if (item.AddressesFk != null)
                {
                    var addr = item.AddressesFk;
                    clientDisplay = $"{addr.Street}"; // sau altă combinație de câmpuri relevante
                }

                dtos.Add(new GetContactListForViewDto
                {
                    ContactList = ObjectMapper.Map<ContactList,ContactListDto>(item),
                    ClientListDisplayProperty = clientDisplay
                });
            }

            return new PagedResultDto<GetContactListForViewDto>(totalCount, dtos);
        }

        [Authorize(SmartConcretePermissions.ContactLists.Edit)]
        public async Task<GetContactListForEditOutput> GetContactListForEdit(Guid Id)
        {
            var contact = await _contactListRepository.GetAsync(Id);
            var dto = ObjectMapper.Map<ContactList,CreateOrEditContactListDto >(contact);

            string clientDisplay = string.Empty;
            if (dto.ClientListId.HasValue)
            {
                var client = await _clientListRepository.GetAsync(dto.ClientListId.Value);
                clientDisplay = $"{client.NumeClient} / {client.LastName} {client.FirstName}";
            }

            return new GetContactListForEditOutput
            {
                ContactList = dto,
                ClientListDisplayProperty = clientDisplay
            };
        }

        [Authorize(SmartConcretePermissions.ContactLists.Create)]
        protected virtual async Task Create(CreateOrEditContactListDto input)
        {
            var entity = ObjectMapper.Map<CreateOrEditContactListDto,ContactList>(input);
            await _contactListRepository.InsertAsync(entity, autoSave: true);
        }

        [Authorize(SmartConcretePermissions.ContactLists.Edit)]
        protected virtual async Task Update(CreateOrEditContactListDto input)
        {
            var entity = await _contactListRepository.GetAsync(input.Id.Value);
            ObjectMapper.Map(input, entity);
            await _contactListRepository.UpdateAsync(entity, autoSave: true);
        }

        public async Task CreateOrEdit(CreateOrEditContactListDto input)
        {
            if (input.Id == null)
                await Create(input);
            else
                await Update(input);
        }

        [Authorize(SmartConcretePermissions.ContactLists.Delete)]
        public async Task DeleteAsync(Guid Id)
        {
            await _contactListRepository.DeleteAsync(Id);
        }

        [Authorize(SmartConcretePermissions.ContactLists.Default)]
        public async Task<List<ContactListClientListLookupTableDto>> GetAllClientListForTableDropdown()
        {
            var list = await _clientListRepository.GetQueryableAsync();
            return await AsyncExecuter.ToListAsync(
                list.Select(client => new ContactListClientListLookupTableDto
                {
                    Id = client.Id,
                    DisplayName = $"{client.NumeClient} / {client.LastName} {client.FirstName}"
                })
            );
        }
    }
}
