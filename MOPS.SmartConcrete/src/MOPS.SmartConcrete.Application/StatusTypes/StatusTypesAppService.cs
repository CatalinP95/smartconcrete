using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using MOPS.SmartConcrete.StatusTypes.Dtos;
using MOPS.SmartConcrete.Permissions;

namespace MOPS.SmartConcrete.StatusTypes
{
    [Authorize(SmartConcretePermissions.StatusTypes.Default)]
    public class StatusTypesAppService : ApplicationService, IStatusTypesAppService
    {
        private readonly IRepository<StatusType, Guid> _statusTypeRepository;

        public StatusTypesAppService(IRepository<StatusType, Guid> statusTypeRepository)
        {
            _statusTypeRepository = statusTypeRepository;
        }

        public async Task<PagedResultDto<GetStatusTypeForViewDto>> GetAll()
        {
            var query = await _statusTypeRepository.GetQueryableAsync();

           

            var totalCount = await AsyncExecuter.CountAsync(query);

            var items = await AsyncExecuter.ToListAsync(
                query
            );

            var dtos = items.Select(x => new GetStatusTypeForViewDto
            {
                StatusType = ObjectMapper.Map<StatusType, StatusTypeDto>(x)
            }).ToList();

            return new PagedResultDto<GetStatusTypeForViewDto>(totalCount, dtos);
        }

        [Authorize(SmartConcretePermissions.StatusTypes.Edit)]
        public async Task<GetStatusTypeForEditOutput> GetStatusTypeForEdit(Guid Id)
        {
            var statusType = await _statusTypeRepository.GetAsync(Id);

            return new GetStatusTypeForEditOutput
            {
                StatusType = ObjectMapper.Map<StatusType, CreateOrEditStatusTypeDto>(statusType)
            };
        }

        public async Task CreateOrEdit(CreateOrEditStatusTypeDto input)
        {
            if (input.Id == null || input.Id == Guid.Empty)
            {
                await Create(input);
            } else
            {
                await Update(input);
            }
        }

        [Authorize(SmartConcretePermissions.StatusTypes.Create)]
        protected virtual async Task Create(CreateOrEditStatusTypeDto input)
        {
            var entity = ObjectMapper.Map<CreateOrEditStatusTypeDto, StatusType>(input);
            await _statusTypeRepository.InsertAsync(entity, autoSave: true);
        }

        [Authorize(SmartConcretePermissions.StatusTypes.Edit)]
        protected virtual async Task Update(CreateOrEditStatusTypeDto input)
        {
            var entity = await _statusTypeRepository.GetAsync(input.Id.Value);
            ObjectMapper.Map(input, entity);
            await _statusTypeRepository.UpdateAsync(entity, autoSave: true);
        }

        [Authorize(SmartConcretePermissions.StatusTypes.Delete)]
        public async Task DeleteAsync(Guid Id)
        {
            await _statusTypeRepository.DeleteAsync(Id);
        }
    }
}
