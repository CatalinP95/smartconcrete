using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using MOPS.SmartConcrete.ClientXCodes.Dtos;
using MOPS.SmartConcrete.ClientLists;
using MOPS.SmartConcrete.Products;
using MOPS.SmartConcrete.Permissions;

namespace MOPS.SmartConcrete.ClientXCodes
{
    [Authorize(SmartConcretePermissions.ClientXCodes.Default)]
    public class ClientXCodesAppService : ApplicationService, IClientXCodesAppService
    {
        private readonly IRepository<ClientXCode, Guid> _clientXCodeRepository;
        private readonly IRepository<Address.Address, Guid> _addressRepository;
        private readonly IRepository<Product, Guid> _productRepository;

        public ClientXCodesAppService(
            IRepository<ClientXCode, Guid> clientXCodeRepository,
            IRepository<Address.Address, Guid> addressRepository,
            IRepository<Product, Guid> productRepository)
        {
            _clientXCodeRepository = clientXCodeRepository;
            _addressRepository = addressRepository;
            _productRepository = productRepository;
        }

        public async Task<PagedResultDto<GetClientXCodeForViewDto>> GetAll()
        {
            var query = await _clientXCodeRepository.GetQueryableAsync();



            var totalCount = await AsyncExecuter.CountAsync(query);

            // obținem listele asociate din repo-uri
            var clientXCodes = await AsyncExecuter.ToListAsync(query);
            var addressIds = clientXCodes.Where(x => x.AddressId != null).Select(x => x.AddressId!.Value).Distinct().ToList();
            var addresses = await _addressRepository.GetListAsync(a => addressIds.Contains(a.Id));
            var productIds = clientXCodes.Where(x => x.ProductId != null).Select(x => x.ProductId!.Value).Distinct().ToList();
            var products = await _productRepository.GetListAsync(p => productIds.Contains(p.Id));

            var dtos = clientXCodes.Select(x => new GetClientXCodeForViewDto
            {
                ClientXCode = ObjectMapper.Map<ClientXCode,ClientXCodeDto>(x),
                Address = x.AddressId != null ? addresses.FirstOrDefault(a => a.Id == x.AddressId)?.Street ?? string.Empty : string.Empty,
                ProductDisplayProperty = x.ProductId != null ? $"{products.FirstOrDefault(p => p.Id == x.ProductId)?.Name} {products.FirstOrDefault(p => p.Id == x.ProductId)?.Class}" : string.Empty
            }).ToList();

            return new PagedResultDto<GetClientXCodeForViewDto>(totalCount, dtos);
        }

        [Authorize(SmartConcretePermissions.ClientXCodes.Edit)]
        public async Task<GetClientXCodeForEditOutput> GetClientXCodeForEdit(Guid Id)
        {
            var entity = await _clientXCodeRepository.GetAsync(Id);

            string addressName = string.Empty;
            if (entity.AddressId != null)
            {
                var addr = await _addressRepository.GetAsync(entity.AddressId.Value);
                addressName = addr?.Street ?? string.Empty;
            }

            string productDisplay = string.Empty;
            if (entity.ProductId != null)
            {
                var prod = await _productRepository.GetAsync(entity.ProductId.Value);
                productDisplay = $"{prod.Name} {prod.Class}";
            }

            return new GetClientXCodeForEditOutput
            {
                ClientXCode = ObjectMapper.Map<ClientXCode,CreateOrEditClientXCodeDto >(entity),
                Address = addressName,
                ProductDisplayProperty = productDisplay
            };
        }

        [Authorize(SmartConcretePermissions.ClientXCodes.Create)]
        protected virtual async Task Create(CreateOrEditClientXCodeDto input)
        {
            var entity = ObjectMapper.Map<CreateOrEditClientXCodeDto,ClientXCode>(input);
            await _clientXCodeRepository.InsertAsync(entity, autoSave: true);
        }

        [Authorize(SmartConcretePermissions.ClientXCodes.Edit)]
        protected virtual async Task Update(CreateOrEditClientXCodeDto input)
        {
            var entity = await _clientXCodeRepository.GetAsync(input.Id.Value);
            ObjectMapper.Map(input, entity);
            await _clientXCodeRepository.UpdateAsync(entity, autoSave: true);
        }

        public async Task CreateOrEdit(CreateOrEditClientXCodeDto input)
        {
            if (input.Id == null)
                await Create(input);
            else
                await Update(input);
        }

        [Authorize(SmartConcretePermissions.ClientXCodes.Delete)]
        public async Task DeleteAsync(Guid Id)
        {
            await _clientXCodeRepository.DeleteAsync(Id);
        }

        [Authorize(SmartConcretePermissions.ClientXCodes.Default)]
        public async Task<List<ClientXCodeClientListLookupTableDto>> GetAllClientListForTableDropdown()
        {
            var query = await _addressRepository.GetQueryableAsync();
            return await AsyncExecuter.ToListAsync(
                query.Select(a => new ClientXCodeClientListLookupTableDto
                {
                    Id = a.Id,
                    DisplayName = a.Street ?? string.Empty
                })
            );
        }

        [Authorize(SmartConcretePermissions.ClientXCodes.Default)]
        public async Task<List<ClientXCodeProductLookupTableDto>> GetAllProductForTableDropdown()
        {
            var query = await _productRepository.GetQueryableAsync();
            return await AsyncExecuter.ToListAsync(
                query.Select(p => new ClientXCodeProductLookupTableDto
                {
                    Id = p.Id,
                    DisplayName = $"{p.Name} {p.Class}"
                })
            );
        }


    }
}
