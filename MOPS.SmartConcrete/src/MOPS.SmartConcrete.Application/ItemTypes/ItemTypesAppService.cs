using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using MOPS.SmartConcrete.ItemTypes.Dtos;
using MOPS.SmartConcrete.Permissions;


namespace MOPS.SmartConcrete.ItemTypes
{
    [Authorize(SmartConcretePermissions.ItemTypes.Default)]
    public class ItemTypesAppService : ApplicationService, IItemTypesAppService
    {
        private readonly IRepository<ItemType, Guid> _itemTypeRepository;

        public ItemTypesAppService(
            IRepository<ItemType, Guid> itemTypeRepository)
        {
            _itemTypeRepository = itemTypeRepository;
        }

        public async Task<PagedResultDto<GetItemTypeForViewDto>> GetAll()
        {
            var query = await _itemTypeRepository.WithDetailsAsync();


            var totalCount = await AsyncExecuter.CountAsync(query);

            var list = await AsyncExecuter.ToListAsync(
                query
            );

            var dtos = list.Select(x => new GetItemTypeForViewDto
            {
                ItemType = ObjectMapper.Map<ItemType, ItemTypeDto>(x)
            }).ToList();

            return new PagedResultDto<GetItemTypeForViewDto>(totalCount, dtos);
        }

        public async Task<GetItemTypeForViewDto> GetItemTypeForView(Guid id)
        {
            var entity = await _itemTypeRepository.GetAsync(id);
            return new GetItemTypeForViewDto
            {
                ItemType = ObjectMapper.Map<ItemType, ItemTypeDto>(entity)
            };
        }

        [Authorize(SmartConcretePermissions.ItemTypes.Edit)]
        public async Task<GetItemTypeForEditOutput> GetItemTypeForEdit(Guid Id)
        {
            var entity = await _itemTypeRepository.GetAsync(Id);
            return new GetItemTypeForEditOutput
            {
                ItemType = ObjectMapper.Map<ItemType, CreateOrEditItemTypeDto>(entity)
            };
        }

        [Authorize(SmartConcretePermissions.ItemTypes.Create)]
        public async Task Create(CreateOrEditItemTypeDto input)
        {
            var entity = ObjectMapper.Map<CreateOrEditItemTypeDto, ItemType>(input);
            await _itemTypeRepository.InsertAsync(entity, autoSave: true);
        }

        [Authorize(SmartConcretePermissions.ItemTypes.Edit)]
        public async Task Update(CreateOrEditItemTypeDto input)
        {
            var entity = await _itemTypeRepository.GetAsync(input.Id.Value);
            ObjectMapper.Map(input, entity); // mapping 2 parametri: sursa -> destinatie
            await _itemTypeRepository.UpdateAsync(entity, autoSave: true);
        }

        public async Task CreateOrEdit(CreateOrEditItemTypeDto input)
        {
            if (input.Id == null || input.Id == Guid.Empty)
                await Create(input);
            else
                await Update(input);
        }

        [Authorize(SmartConcretePermissions.ItemTypes.Delete)]
        public async Task DeleteAsync(Guid Id)
        {
            await _itemTypeRepository.DeleteAsync(Id);
        }
    }
}
