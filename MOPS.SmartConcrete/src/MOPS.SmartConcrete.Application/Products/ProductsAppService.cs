using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.ObjectMapping;
using MOPS.SmartConcrete.Permissions;
using MOPS.SmartConcrete.Products.Dtos;

namespace MOPS.SmartConcrete.Products
{
    [Authorize(SmartConcretePermissions.Products.Default)]
    public class ProductsAppService : ApplicationService, IProductsAppService
    {
        private readonly IRepository<Product, Guid> _productRepository;



        public ProductsAppService(
            IRepository<Product, Guid> productRepository)
        {
            _productRepository = productRepository;
        }

        public async Task<PagedResultDto<GetProductForViewDto>> GetAll()
        {
            var query = await _productRepository.WithDetailsAsync();

            var totalCount = await AsyncExecuter.CountAsync(query);

            var pagedQuery = query;
                

            var items = await AsyncExecuter.ToListAsync(pagedQuery);

            var dtos = items.Select(x => new GetProductForViewDto
            {
                Product = ObjectMapper.Map<Product, ProductDto>(x)
            }).ToList();

            return new PagedResultDto<GetProductForViewDto>(totalCount, dtos);
        }

        public async Task<GetProductForViewDto> GetProductForView(Guid id)
        {
            var product = await _productRepository.GetAsync(id);
            var dto = ObjectMapper.Map<Product, ProductDto>(product);



            return new GetProductForViewDto
            {
                Product = dto,

            };
        }

        [Authorize(SmartConcretePermissions.Products.Edit)]
        public async Task<GetProductForEditOutput> GetProductForEdit(Guid Id)
        {
            var product = await _productRepository.GetAsync(Id);
            var dto = ObjectMapper.Map<Product, CreateOrEditProductDto>(product);



            return new GetProductForEditOutput
            {
                Product = dto,

            };
        }

        public async Task CreateOrEdit(CreateOrEditProductDto input)
        {
           if (input.Id == Guid.Empty  || input.Id == null)
            {
                await Create(input);
            } else
            {
                await Update(input);
            }
        }

        [Authorize(SmartConcretePermissions.Products.Create)]
        protected virtual async Task Create(CreateOrEditProductDto input)
        {
            var product = ObjectMapper.Map<CreateOrEditProductDto, Product>(input);
         
            // Inserează în baza de date
            await _productRepository.InsertAsync(product, autoSave: true);

            // Id-ul este deja în product.Id
            var productId = product.Id;


        }

        [Authorize(SmartConcretePermissions.Products.Edit)]
        protected virtual async Task Update(CreateOrEditProductDto input)
        {
            var product = await _productRepository.GetAsync(input.Id.Value);
            ObjectMapper.Map(input, product);

        }

        [Authorize(SmartConcretePermissions.Products.Delete)]
        public async Task DeleteAsync(Guid Id)
        {

            await _productRepository.DeleteAsync(Id);
        }

 

  


      

        [Authorize(SmartConcretePermissions.Products.Default)]
        public async Task<List<ProductLookupTableDto>> GetAllProductsForTableDropdown()
        {
            var query = await _productRepository.GetQueryableAsync();

            var list = await AsyncExecuter.ToListAsync(
                query.Select(p => new ProductLookupTableDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Code = p.Code,
                    Class = p.Class,
                    Description = p.Description
                })
            );

            return list;
        } 
    }
}
