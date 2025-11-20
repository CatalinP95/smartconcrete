using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Entities;
using MOPS.SmartConcrete.Statuses.Dtos;
using MOPS.SmartConcrete.Permissions;
using MOPS.SmartConcrete.StatusTypes;

namespace MOPS.SmartConcrete.Statuses
{
    [Authorize(SmartConcretePermissions.Status.Default)]
    public class StatusesAppService : ApplicationService, IStatusesAppService
    {
        private readonly IRepository<Status, Guid> _statusRepository;
        private readonly IRepository<StatusType, Guid> _lookupStatusTypeRepository;

        public StatusesAppService(
            IRepository<Status, Guid> statusRepository,
            IRepository<StatusType, Guid> lookupStatusTypeRepository)
        {
            _statusRepository = statusRepository;
            _lookupStatusTypeRepository = lookupStatusTypeRepository;
        }

        public async Task<PagedResultDto<GetStatusForViewDto>> GetAll()
        {
            var query = await _statusRepository.WithDetailsAsync(x => x.StatusTypeFk);



            var totalCount = await AsyncExecuter.CountAsync(query);

            var items = await AsyncExecuter.ToListAsync(query);

            var dtos = items.Select(x => new GetStatusForViewDto
            {
                Status = ObjectMapper.Map<Status, StatusDto>(x),
                StatusTypeName = x.StatusTypeFk != null ? x.StatusTypeFk.Name : string.Empty
            }).ToList();

            return new PagedResultDto<GetStatusForViewDto>(totalCount, dtos);
        }

        public async Task<GetStatusForViewDto> GetStatusForView(Guid id)
        {
            var status = await _statusRepository.GetAsync(id);
            var dto = ObjectMapper.Map<Status, StatusDto>(status);

            var statusType = status.StatusTypeId.HasValue
                ? await _lookupStatusTypeRepository.FindAsync(status.StatusTypeId.Value)
                : null;

            return new GetStatusForViewDto
            {
                Status = dto,
                StatusTypeName = statusType?.Name ?? string.Empty
            };
        }

        [Authorize(SmartConcretePermissions.Status.Edit)]
        public async Task<GetStatusForEditOutput> GetStatusForEdit(Guid Id)
        {
            var status = await _statusRepository.GetAsync(Id);
            var dto = ObjectMapper.Map<Status, CreateOrEditStatusDto>(status);

            var statusType = dto.StatusTypeId.HasValue
                ? await _lookupStatusTypeRepository.FindAsync(dto.StatusTypeId.Value)
                : null;

            return new GetStatusForEditOutput
            {
                Status = dto,
                StatusTypeName = statusType?.Name ?? string.Empty
            };
        }

        public async Task CreateOrEdit(CreateOrEditStatusDto input)
        {
           if (input.Id == Guid.Empty  || input.Id == null)
            {
                await Create(input);
            } else
            {
                await Update(input);
            }
        }

        [Authorize(SmartConcretePermissions.Status.Create)]
        protected virtual async Task Create(CreateOrEditStatusDto input)
        {
            var entity = ObjectMapper.Map<CreateOrEditStatusDto, Status>(input);
            await _statusRepository.InsertAsync(entity, autoSave: true);
        }

        [Authorize(SmartConcretePermissions.Status.Edit)]
        protected virtual async Task Update(CreateOrEditStatusDto input)
        {
            var entity = await _statusRepository.GetAsync(input.Id.Value);
            ObjectMapper.Map(input, entity);
            await _statusRepository.UpdateAsync(entity, autoSave: true);
        }

        [Authorize(SmartConcretePermissions.Status.Delete)]
        public async Task DeleteAsync(Guid Id)
        {
            await _statusRepository.DeleteAsync(Id);
        }



        [Authorize(SmartConcretePermissions.Status.Default)]
        public async Task<List<StatusStatusTypeLookupTableDto>> GetAllStatusTypeForTableDropdown()
        {
            var query = await _lookupStatusTypeRepository.GetQueryableAsync();

            return await AsyncExecuter.ToListAsync(
                query.Select(x => new StatusStatusTypeLookupTableDto
                {
                    Id = x.Id,
                    DisplayName = x.Name ?? string.Empty
                })
            );
        }
    }
}
