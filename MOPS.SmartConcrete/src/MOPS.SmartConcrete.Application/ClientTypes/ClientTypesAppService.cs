using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using MOPS.SmartConcrete.ClientTypes.Dtos;
using MOPS.SmartConcrete.Permissions;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;

namespace MOPS.SmartConcrete.ClientTypes
{
    [Authorize(SmartConcretePermissions.ClientTypes.Default)]
    public class ClientTypesAppService : ApplicationService, IClientTypesAppService
    {
        private readonly IRepository<ClientType, Guid> _clientTypeRepository;

        public ClientTypesAppService(IRepository<ClientType, Guid> clientTypeRepository)
        {
            _clientTypeRepository = clientTypeRepository;
        }

        public async Task<PagedResultDto<GetClientTypeForViewDto>> GetAll()
        {
            var query = await _clientTypeRepository.GetQueryableAsync();

            var totalCount = await AsyncExecuter.CountAsync(query);

            var clientTypes = await AsyncExecuter.ToListAsync(
                query
            );

            var dtos = clientTypes.Select(x => new GetClientTypeForViewDto
            {
                ClientType = ObjectMapper.Map<ClientType,ClientTypeDto>(x)
            }).ToList();

            return new PagedResultDto<GetClientTypeForViewDto>(totalCount, dtos);
        }

        [Authorize(SmartConcretePermissions.ClientTypes.Edit)]
        public async Task<GetClientTypeForEditOutput> GetClientTypeForEdit(Guid Id)
        {
            var clientType = await _clientTypeRepository.GetAsync(Id);
            return new GetClientTypeForEditOutput
            {
                ClientType = ObjectMapper.Map<ClientType,CreateOrEditClientTypeDto>(clientType)
            };
        }

        public async Task CreateOrEdit(CreateOrEditClientTypeDto input)
        {
            if (input.Id == null || input.Id == Guid.Empty)
            {
                await Create(input);
            } else
            {
                await Update(input);
            }
        }

        [Authorize(SmartConcretePermissions.ClientTypes.Create)]
        protected virtual async Task Create(CreateOrEditClientTypeDto input)
        {
            var clientType = ObjectMapper.Map<CreateOrEditClientTypeDto,ClientType>(input);
            await _clientTypeRepository.InsertAsync(clientType);
        }

        [Authorize(SmartConcretePermissions.ClientTypes.Edit)]
        protected virtual async Task Update(CreateOrEditClientTypeDto input)
        {
            var clientType = await _clientTypeRepository.GetAsync(input.Id.Value);
            ObjectMapper.Map(input, clientType);
        }

        [Authorize(SmartConcretePermissions.ClientTypes.Delete)]
        public async Task DeleteAsync(Guid Id)
        {
            await _clientTypeRepository.DeleteAsync(Id);
        }
    }
}
