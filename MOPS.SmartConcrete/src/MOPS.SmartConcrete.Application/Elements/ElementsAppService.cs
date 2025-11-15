using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using MOPS.SmartConcrete.Elements.Dtos;
using MOPS.SmartConcrete.Elements;
using MOPS.SmartConcrete.Permissions;

namespace MOPS.SmartConcrete.Elements
{
    [Authorize(SmartConcretePermissions.Elements.Default)]
    public class ElementsAppService : ApplicationService, IElementsAppService
    {
        private readonly IRepository<Element, Guid> _elementRepository;

        public ElementsAppService(IRepository<Element, Guid> elementRepository)
        {
            _elementRepository = elementRepository;
        }

        public async Task<PagedResultDto<GetElementForViewDto>> GetAll()
        {
            var query = await _elementRepository.WithDetailsAsync();


            var totalCount = await AsyncExecuter.CountAsync(query);

            var list = await AsyncExecuter.ToListAsync(
                query
            );

            var dtos = list.Select(x => new GetElementForViewDto
            {
                Element = ObjectMapper.Map<Element, ElementDto>(x)
            }).ToList();

            return new PagedResultDto<GetElementForViewDto>(totalCount, dtos);
        }

        [Authorize(SmartConcretePermissions.Elements.Edit)]
        public async Task<GetElementForEditOutput> GetElementForEdit(Guid Id)
        {
            var element = await _elementRepository.GetAsync(Id);
            return new GetElementForEditOutput
            {
                Element = ObjectMapper.Map<Element, CreateOrEditElementDto>(element)
            };
        }

        [Authorize(SmartConcretePermissions.Elements.Create)]
        protected async Task Create(CreateOrEditElementDto input)
        {
            var entity = ObjectMapper.Map<CreateOrEditElementDto, Element>(input);
            await _elementRepository.InsertAsync(entity, autoSave: true);
        }

        [Authorize(SmartConcretePermissions.Elements.Edit)]
        protected async Task Update(CreateOrEditElementDto input)
        {
            var entity = await _elementRepository.GetAsync(input.Id.Value);
            ObjectMapper.Map(input, entity); // mapping 2 parametri
            await _elementRepository.UpdateAsync(entity, autoSave: true);
        }

        public async Task CreateOrEdit(CreateOrEditElementDto input)
        {
            if (input.Id == null || input.Id == Guid.Empty)
                await Create(input);
            else
                await Update(input);
        }

        [Authorize(SmartConcretePermissions.Elements.Delete)]
        public async Task DeleteAsync(Guid Id)
        {
            await _elementRepository.DeleteAsync(Id);
        }
    }
}
