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
using Microsoft.EntityFrameworkCore;
using MOPS.SmartConcrete.ItemTypes;
using MOPS.SmartConcrete.MeasuringUnits;
using MOPS.SmartConcrete.ItemTypes.Dtos;
using MOPS.SmartConcrete.MeasuringUnits.Dtos;

namespace MOPS.SmartConcrete.Products
{
    [Authorize(SmartConcretePermissions.Products.Default)]
    public class ProductsAppService : ApplicationService, IProductsAppService
    {
        private readonly IRepository<Product, Guid> _productRepository;
        private readonly IRepository<ProductBillOfMaterials.ProductBillOfMaterial, Guid> _productMaterialRepository;
        private readonly IRepository<ItemType, Guid> _itemTypeRepository;
        private readonly IRepository<MeasuringUnit, Guid> _measuringUnitRepository;


        public ProductsAppService(
            IRepository<Product, Guid> productRepository
            , IRepository<ProductBillOfMaterials.ProductBillOfMaterial, Guid> productMaterialRepository
            , IRepository<ItemType, Guid> itemTypeRepository
            , IRepository<MeasuringUnit, Guid> measuringUnitRepository)
        {
            _productRepository = productRepository;
            _productMaterialRepository = productMaterialRepository;
            _itemTypeRepository = itemTypeRepository;
            _measuringUnitRepository = measuringUnitRepository; 
        }

        public async Task<PagedResultDto<GetProductForViewDto>> GetAll()
        {
            var query = await _productRepository.WithDetailsAsync(t=>t.ItemTypeFk, t=>t.MeasuringUnitFk);

            var totalCount = await AsyncExecuter.CountAsync(query);

            var pagedQuery = query;
                

            var items = await AsyncExecuter.ToListAsync(pagedQuery);

            var dtos = items.Select(x => new GetProductForViewDto
            {
                Product = ObjectMapper.Map<Product, ProductDto>(x),
                ItemTypeName = x.ItemTypeFk?.Name ?? "",
                MeasuringUnitName = x.MeasuringUnitFk?.Name ?? ""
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
            GetProductForEditOutput output = new GetProductForEditOutput();
            var query = await _productRepository.WithDetailsAsync(
                          t => t.MeasuringUnitFk,
                          t => t.ItemTypeFk
                      );

            var product = await query.FirstOrDefaultAsync(t => t.Id == Id);

            var dto = ObjectMapper.Map<Product, CreateOrEditProductDto>(product);
            output = new GetProductForEditOutput
            {
                Product = dto,
                ItemTypeName = product.ItemTypeFk?.Name,
                MeasuringUnitName = product.MeasuringUnitFk?.Name,

            };

            output.productBillOfMaterialsDtos = new List<ProductBillOfMaterialsDto>();  
            var materialQuery = await _productMaterialRepository.WithDetailsAsync(
                          t => t.ToConsumeFk,
                          t => t.MeasuringUnitFk
                      );
            var materials = await materialQuery.Where(t => t.ToProduceId == Id).ToListAsync();

            output.productBillOfMaterialsDtos = materials.Select(x => new ProductBillOfMaterialsDto
            {
                Id = x.Id,
                ToProduceId = x.ToProduceId,
                ToConsumeId = x.ToConsumeId,
                Qtty = x.Qtty,
                MeasuringUnitId = x.MeasuringUnitId,
            }).ToList();


            return output;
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

            foreach (var item in input.ProductBillOfMaterials ?? new List<CreateOrEditProductBillOfMaterialsDto>())
            {
                var productMaterial = ObjectMapper.Map<CreateOrEditProductBillOfMaterialsDto, ProductBillOfMaterials.ProductBillOfMaterial>(item);
                productMaterial.ToProduceId = productId;
                await _productMaterialRepository.InsertAsync(productMaterial, autoSave: true);
            }


        }

        [Authorize(SmartConcretePermissions.Products.Edit)]
        protected virtual async Task Update(CreateOrEditProductDto input)
        {
            var product = await _productRepository.GetAsync(input.Id.Value);
            ObjectMapper.Map(input, product);
            foreach (var item in input.ProductBillOfMaterials ?? new List<CreateOrEditProductBillOfMaterialsDto>())
            {
                if (item.Id == null || item.Id == Guid.Empty)
                {
                    var productMaterial = ObjectMapper.Map<CreateOrEditProductBillOfMaterialsDto, ProductBillOfMaterials.ProductBillOfMaterial>(item);
                    productMaterial.ToProduceId = product.Id;
                    await _productMaterialRepository.InsertAsync(productMaterial, autoSave: true);
                } else
                {
                    var productMaterial = await _productMaterialRepository.GetAsync(item.Id.Value);
                    ObjectMapper.Map(item, productMaterial);
                }
            }


        }

        [Authorize(SmartConcretePermissions.Products.Delete)]
        public async Task DeleteAsync(Guid Id)
        {
            var productMaterials = await _productMaterialRepository.GetListAsync(t => t.ToProduceId == Id);
            foreach (var item in productMaterials)
            {
                await _productMaterialRepository.DeleteAsync(item.Id);
            }
            await _productRepository.DeleteAsync(Id);
        }

 

        public async Task <List<ItemTypeDto>> GetAllItemTypeForTableDropdown()
        {
            var query = await _itemTypeRepository.GetQueryableAsync();
            var list = await AsyncExecuter.ToListAsync(
                query.Select(i => new ItemTypeDto
                {
                    Id = i.Id,
                    Name = i.Name,
                    Code = i.Code,
                })
            );
            return list;
        }

        public async Task<List<MeasuringUnitDto>> GetAllMeasuringUnitForTableDropdown()
        {
            var query = await _measuringUnitRepository.GetQueryableAsync();
            var list = await AsyncExecuter.ToListAsync(
                query.Select(m => new MeasuringUnitDto
                {
                    Id = m.Id,
                    Name = m.Name,
                    Code = m.Code,
                })
            );
            return list;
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
