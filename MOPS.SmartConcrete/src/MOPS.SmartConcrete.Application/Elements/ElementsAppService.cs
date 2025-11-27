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
using MOPS.SmartConcrete.ElementXProduct.Dtos;

namespace MOPS.SmartConcrete.Elements
{
    [Authorize(SmartConcretePermissions.Elements.Default)]
    public class ElementsAppService : ApplicationService, IElementsAppService
    {
        private readonly IRepository<Element, Guid> _elementRepository;
        private readonly IRepository<ElementXProduct.ElementXProduct, Guid> _elementXProductRepository;

        public ElementsAppService(IRepository<Element, Guid> elementRepository, IRepository<ElementXProduct.ElementXProduct, Guid> elementXProductRepository)
        {
            _elementRepository = elementRepository;
            _elementXProductRepository = elementXProductRepository;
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
            GetElementForEditOutput output = new GetElementForEditOutput();


            var element = await _elementRepository.GetAsync(Id);
            output = new GetElementForEditOutput
            {
                Element = ObjectMapper.Map<Element, CreateOrEditElementDto>(element)
            };


            output.Element.createOrEditElementXProductDtos = new List<CreateOrEditElementXProductDto>();
            var elementXProducts = await _elementXProductRepository.GetListAsync(e => e.ElementId == Id);
            foreach (var item in elementXProducts)
            {
                var dto = ObjectMapper.Map<ElementXProduct.ElementXProduct, CreateOrEditElementXProductDto>(item);
                output.Element.createOrEditElementXProductDtos.Add(dto);
            }

            return output;
        }

        [Authorize(SmartConcretePermissions.Elements.Create)]
        protected async Task Create(CreateOrEditElementDto input)
        {
            var entity = ObjectMapper.Map<CreateOrEditElementDto, Element>(input);
            await _elementRepository.InsertAsync(entity, autoSave: true);
            var elementId = entity.Id;
            foreach (var item in input.createOrEditElementXProductDtos ?? new List<CreateOrEditElementXProductDto>())
            {
                var elementXProduct = ObjectMapper.Map<CreateOrEditElementXProductDto, ElementXProduct.ElementXProduct>(item);
                elementXProduct.ElementId = elementId;
                await _elementXProductRepository.InsertAsync(elementXProduct, autoSave: true);
            }

        }

        [Authorize(SmartConcretePermissions.Elements.Edit)]
        protected async Task Update(CreateOrEditElementDto input)
        {
            var entity = await _elementRepository.GetAsync(input.Id.Value);
            ObjectMapper.Map(input, entity); // mapping 2 parametri
            await _elementRepository.UpdateAsync(entity, autoSave: true);
            foreach (var elementXProd in input.createOrEditElementXProductDtos ?? new List<CreateOrEditElementXProductDto>())
            {
                if(elementXProd.Id == null || elementXProd.Id == Guid.Empty)
                {
                    var elementXProduct = ObjectMapper.Map<CreateOrEditElementXProductDto, ElementXProduct.ElementXProduct>(elementXProd);
                    elementXProduct.ElementId = entity.Id;
                    await _elementXProductRepository.InsertAsync(elementXProduct, autoSave: true);
                } else
                {
                    var existingElementXProduct = await _elementXProductRepository.GetAsync(elementXProd.Id.Value);
                    ObjectMapper.Map(elementXProd, existingElementXProduct);
                    await _elementXProductRepository.UpdateAsync(existingElementXProduct, autoSave: true);
                }
            }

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
            foreach (var item in await _elementXProductRepository.GetListAsync(e => e.ElementId == Id))
            {
                await _elementXProductRepository.DeleteAsync(item.Id);
            }
            await _elementRepository.DeleteAsync(Id);
        }
    }
}
