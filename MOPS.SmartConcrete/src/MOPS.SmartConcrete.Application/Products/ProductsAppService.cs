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
using MOPS.SmartConcrete.ItemTypes;
using MOPS.SmartConcrete.MeasuringUnits;
using MOPS.SmartConcrete.Products.Dtos;

namespace MOPS.SmartConcrete.Products
{
    [Authorize(SmartConcretePermissions.Products.Default)]
    public class ProductsAppService : ApplicationService, IProductsAppService
    {
        private readonly IRepository<Product, Guid> _productRepository;
        private readonly IRepository<ItemType, Guid> _itemTypeRepository;
        private readonly IRepository<MeasuringUnit, Guid> _measuringUnitRepository;
        private readonly IRepository<ProductBillOfMaterials.ProductBillOfMaterial, Guid> _productBillOfMaterialsRepository;


        public ProductsAppService(
            IRepository<Product, Guid> productRepository,
            IRepository<ItemType, Guid> itemTypeRepository,
            IRepository<MeasuringUnit, Guid> measuringUnitRepository,
            IRepository<ProductBillOfMaterials.ProductBillOfMaterial, Guid> productBillOfMaterialsRepository)
        {
            _productRepository = productRepository;
            _itemTypeRepository = itemTypeRepository;
            _measuringUnitRepository = measuringUnitRepository;
            _productBillOfMaterialsRepository = productBillOfMaterialsRepository;
        }

        public async Task<PagedResultDto<GetProductForViewDto>> GetAll()
        {
            var query = await _productRepository.WithDetailsAsync(p => p.ItemTypeFk, p => p.MeasuringUnitFk);

            var totalCount = await AsyncExecuter.CountAsync(query);

            var pagedQuery = query;
                

            var items = await AsyncExecuter.ToListAsync(pagedQuery);

            var dtos = items.Select(x => new GetProductForViewDto
            {
                Product = ObjectMapper.Map<Product, ProductDto>(x),
                ItemTypeName = x.ItemTypeFk?.Name ?? string.Empty,
                MeasuringUnitName = x.MeasuringUnitFk?.Name ?? string.Empty
            }).ToList();

            return new PagedResultDto<GetProductForViewDto>(totalCount, dtos);
        }

        public async Task<GetProductForViewDto> GetProductForView(Guid id)
        {
            var product = await _productRepository.GetAsync(id);
            var dto = ObjectMapper.Map<Product, ProductDto>(product);

            string itemTypeName = null;
            string measuringUnitName = null;

            if (dto.ItemTypeId.HasValue)
            {
                var itemType = await _itemTypeRepository.FindAsync(dto.ItemTypeId.Value);
                itemTypeName = itemType?.Name ?? string.Empty;
            }

            if (dto.MeasuringUnitId.HasValue)
            {
                var unit = await _measuringUnitRepository.FindAsync(dto.MeasuringUnitId.Value);
                measuringUnitName = unit?.Name ?? string.Empty;
            }

            dto.ProductBillOfMaterials = await GetProductBillOfMaterialsAsync<ProductBillOfMaterialsDto>(id);

            return new GetProductForViewDto
            {
                Product = dto,
                ItemTypeName = itemTypeName,
                MeasuringUnitName = measuringUnitName
            };
        }

        [Authorize(SmartConcretePermissions.Products.Edit)]
        public async Task<GetProductForEditOutput> GetProductForEdit(Guid Id)
        {
            var product = await _productRepository.GetAsync(Id);
            var dto = ObjectMapper.Map<Product, CreateOrEditProductDto>(product);

            string itemTypeName = null;
            string measuringUnitName = null;

            if (dto.ItemTypeId.HasValue)
            {
                var itemType = await _itemTypeRepository.FindAsync(dto.ItemTypeId.Value);
                itemTypeName = itemType?.Name ?? string.Empty;
            }

            if (dto.MeasuringUnitId.HasValue)
            {
                var unit = await _measuringUnitRepository.FindAsync(dto.MeasuringUnitId.Value);
                measuringUnitName = unit?.Name ?? string.Empty;
            }

            dto.ProductBillOfMaterials = await GetProductBillOfMaterialsAsync<CreateOrEditProductBillOfMaterialsDto>(Id);

            return new GetProductForEditOutput
            {
                Product = dto,
                ItemTypeName = itemTypeName,
                MeasuringUnitName = measuringUnitName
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

            // Folosește productId pentru BOM
            await CreateProductBillOfMaterials(productId, input.ProductBillOfMaterials);

        }

        [Authorize(SmartConcretePermissions.Products.Edit)]
        protected virtual async Task Update(CreateOrEditProductDto input)
        {
            var product = await _productRepository.GetAsync(input.Id.Value);
            ObjectMapper.Map(input, product);

            await UpdateProductBillOfMaterials(input.Id.Value, input.ProductBillOfMaterials);
        }

        [Authorize(SmartConcretePermissions.Products.Delete)]
        public async Task DeleteAsync(Guid Id)
        {
            await DeleteProductBillOfMaterials(Id);
            await _productRepository.DeleteAsync(Id);
        }

 

        [Authorize(SmartConcretePermissions.Products.Default)]
        public async Task<List<ProductItemTypeLookupTableDto>> GetAllItemTypeForTableDropdown()
        {
            var query = await _itemTypeRepository.GetQueryableAsync();
            return await AsyncExecuter.ToListAsync(
                query.Select(x => new ProductItemTypeLookupTableDto
                {
                    Id = x.Id,
                    DisplayName = x.Name ?? string.Empty
                }));
        }

        [Authorize(SmartConcretePermissions.Products.Default)]
        public async Task<List<ProductMeasuringUnitLookupTableDto>> GetAllMeasuringUnitForTableDropdown()
        {
            var query = await _measuringUnitRepository.GetQueryableAsync();
            return await AsyncExecuter.ToListAsync(
                query.Select(x => new ProductMeasuringUnitLookupTableDto
                {
                    Id = x.Id,
                    DisplayName = x.Name ?? string.Empty
                }));
        }

        // --- ProductBillOfMaterials helpers ---
        private async Task<List<T>> GetProductBillOfMaterialsAsync<T>(Guid productId) where T : new()
        {


            var bomQuery = await _productBillOfMaterialsRepository.GetQueryableAsync();
            var productQuery = await _productRepository.GetQueryableAsync();

            var query = from bom in bomQuery
                        join prod in productQuery on bom.ToConsumeId equals prod.Id into prodJoin
                        from prod in prodJoin.DefaultIfEmpty()
                        where bom.ToProduceId == productId
                        select new
                        {
                            bom.Id,
                            bom.ToProduceId,
                            bom.ToConsumeId,
                            bom.Qtty,
                            Code = prod != null ? prod.Code : string.Empty,
                            Description = prod != null ? prod.Description : string.Empty,
                            Class = prod != null ? prod.Class : string.Empty
                        };

            var result = await AsyncExecuter.ToListAsync(query);

            var items = await AsyncExecuter.ToListAsync(query);

            return items.Select(b =>
            {
                dynamic dto = new T();
                dto.Id = b.Id;
                dto.ToProduceId = b.ToProduceId;
                dto.ToConsumeId = b.ToConsumeId;
                dto.Qtty = b.Qtty;
                dto.Code = b.Code;
                dto.Description = b.Description;
                dto.Class = b.Class;
                return (T)dto;
            }).ToList();
        }

        private async Task CreateProductBillOfMaterials(Guid productId, List<CreateOrEditProductBillOfMaterialsDto> boms)
        {
            if (boms == null) return;
            foreach (var bomDto in boms)
            {
                var bom = ObjectMapper.Map<CreateOrEditProductBillOfMaterialsDto,ProductBillOfMaterials.ProductBillOfMaterial>(bomDto);
                bom.ToProduceId = productId;
                await _productBillOfMaterialsRepository.InsertAsync(bom);
            }
        }

        private async Task UpdateProductBillOfMaterials(Guid productId, List<CreateOrEditProductBillOfMaterialsDto> incomingBOMs)
        {
            incomingBOMs ??= new List<CreateOrEditProductBillOfMaterialsDto>();

            var existingBOMsQuery = await _productBillOfMaterialsRepository.GetQueryableAsync();

            var existingBOMs = await AsyncExecuter.ToListAsync(
                existingBOMsQuery.Where(b => b.ToProduceId == productId)
            );

            foreach (var bomDto in incomingBOMs)
            {
                if (bomDto.Id == Guid.Empty)
                {
                    var newBom = ObjectMapper.Map<CreateOrEditProductBillOfMaterialsDto,ProductBillOfMaterials.ProductBillOfMaterial>(bomDto);
                    newBom.ToProduceId = productId;
                    await _productBillOfMaterialsRepository.InsertAsync(newBom);
                } else
                {
                    var existing = existingBOMs.FirstOrDefault(b => b.Id == bomDto.Id);
                    if (existing != null)
                    {
                        ObjectMapper.Map(bomDto, existing);
                    }
                }
            }

            var incomingIds = incomingBOMs.Where(b => b.Id != Guid.Empty).Select(b => b.Id).ToList();
            var toDelete = existingBOMs.Where(b => !incomingIds.Contains(b.Id)).ToList();

            foreach (var bom in toDelete)
            {
                await _productBillOfMaterialsRepository.DeleteAsync(bom);
            }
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

        private async Task DeleteProductBillOfMaterials(Guid productId)
        {
            var bomsQuery = await _productBillOfMaterialsRepository.GetQueryableAsync();

            var boms = await AsyncExecuter.ToListAsync(
                bomsQuery.Where(b => b.ToProduceId == productId || b.ToConsumeId == productId)
            );

            foreach (var bom in boms)
            {
                await _productBillOfMaterialsRepository.DeleteAsync(bom, autoSave: true);
            }
        }
    }
}
