using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using MOPS.SmartConcrete.Addresses.Dtos;
using MOPS.SmartConcrete.Permissions;
using MOPS.SmartConcrete.ClientLists;
using Volo.Abp.Domain.Entities;


namespace MOPS.SmartConcrete.Addresses
{
    [Authorize(SmartConcretePermissions.Addresses.Default)]
    public class AddressesAppService : ApplicationService, IAddressesAppService
    {
        private readonly IRepository<Address.Address, Guid> _addressRepository;
        private readonly IRepository<ClientList, Guid> _clientListRepository;

        public AddressesAppService(
            IRepository<Address.Address, Guid> addressRepository,
            IRepository<ClientList, Guid> clientListRepository)
        {
            _addressRepository = addressRepository;
            _clientListRepository = clientListRepository;
        }

        public async Task<PagedResultDto<GetAddressForViewDto>> GetAll()
        {
            var query = await _addressRepository.WithDetailsAsync(x => x.ClientListFk);
    

            var totalCount = await AsyncExecuter.CountAsync(query);

            var items = await AsyncExecuter.ToListAsync(
                query
            );

            var dtos = items.Select(x => new GetAddressForViewDto
            {
                Address = ObjectMapper.Map<Address.Address, AddressDto>(x),
                ClientListDisplayProperty = x.ClientListFk != null
                    ? $"{x.ClientListFk.NumeClient} / {x.ClientListFk.LastName} {x.ClientListFk.FirstName}"
                    : string.Empty
            }).ToList();

            return new PagedResultDto<GetAddressForViewDto>(totalCount, dtos);
        }

        public async Task<GetAddressForViewDto> GetAddressForView(Guid id)
        {
            var address = await _addressRepository.GetAsync(id);
            var dto = ObjectMapper.Map<Address.Address, AddressDto>(address);

            var client = address.ClientListId.HasValue
                ? await _clientListRepository.FindAsync(address.ClientListId.Value)
                : null;

            return new GetAddressForViewDto
            {
                Address = dto,
                ClientListDisplayProperty = client != null
                    ? $"{client.NumeClient} / {client.LastName} {client.FirstName}"
                    : string.Empty
            };
        }

        [Authorize(SmartConcretePermissions.Addresses.Edit)]
        public async Task<GetAddressForEditOutput> GetAddressForEdit(Guid Id)
        {
            var address = await _addressRepository.GetAsync(Id);
            var dto = ObjectMapper.Map<Address.Address, CreateOrEditAddressDto>(address);

            var client = dto.ClientListId.HasValue
                ? await _clientListRepository.FindAsync(dto.ClientListId.Value)
                : null;

            return new GetAddressForEditOutput
            {
                Address = dto,
                ClientListDisplayProperty = client != null
                    ? $"{client.NumeClient} / {client.LastName} {client.FirstName}"
                    : string.Empty
            };
        }

        [Authorize(SmartConcretePermissions.Addresses.Create)]
        public async Task Create(CreateOrEditAddressDto input)
        {
            var entity = ObjectMapper.Map<CreateOrEditAddressDto, Address.Address>(input);
            await _addressRepository.InsertAsync(entity, autoSave: true);
        }

        [Authorize(SmartConcretePermissions.Addresses.Edit)]
        public async Task Update(CreateOrEditAddressDto input)
        {
            var entity = await _addressRepository.GetAsync(input.Id.Value);
            ObjectMapper.Map(input, entity);
            await _addressRepository.UpdateAsync(entity, autoSave: true);
        }

     

        [Authorize(SmartConcretePermissions.Addresses.Default)]
        public async Task<List<AddressClientListLookupTableDto>> GetAllClientListForTableDropdown()
        {
            var query = await _clientListRepository.GetQueryableAsync();

            var list = await AsyncExecuter.ToListAsync(
                query.Select(x => new AddressClientListLookupTableDto
                {
                    Id = x.Id,
                    DisplayName = $"{x.NumeClient} / {x.LastName} {x.FirstName}"
                })
            );

            return list;
        }


        public async Task CreateOrEdit(CreateOrEditAddressDto input)
        {
           if (input.Id == Guid.Empty  || input.Id == null) { 
                await Create(input); 
            } else { 
                await Update(input); 
            }
        }

        [Authorize(SmartConcretePermissions.Addresses.Delete)]
        public async Task DeleteAsync(Guid Id)
        {
            await _addressRepository.DeleteAsync(Id);
        }
    }
}
