using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using MOPS.SmartConcrete.Positions.Dtos;
using MOPS.SmartConcrete.Permissions;
using Volo.Abp.Domain.Entities;

namespace MOPS.SmartConcrete.Positions
{
    [Authorize(SmartConcretePermissions.Positions.Default)]
    public class PositionsAppService : ApplicationService, IPositionsAppService
    {
        private readonly IRepository<Position, Guid> _positionRepository;

        public PositionsAppService(IRepository<Position, Guid> positionRepository)
        {
            _positionRepository = positionRepository;
        }

        public async Task<PagedResultDto<GetPositionForViewDto>> GetAll()
        {
            var query = await _positionRepository.GetQueryableAsync();

                   

            var totalCount = await AsyncExecuter.CountAsync(query);

            var items = await AsyncExecuter.ToListAsync(
                query   
            );

            var dtos = items.Select(x => new GetPositionForViewDto
            {
                Position = ObjectMapper.Map<Positions.Position, PositionDto>(x)
            }).ToList();

            return new PagedResultDto<GetPositionForViewDto>(totalCount, dtos);
        }

        public async Task<GetPositionForViewDto> GetPositionForView(Guid id)
        {
            var position = await _positionRepository.GetAsync(id);

            return new GetPositionForViewDto
            {
                Position = ObjectMapper.Map<Positions.Position,PositionDto>(position)
            };
        }

        [Authorize(SmartConcretePermissions.Positions.Edit)]
        public async Task<GetPositionForEditOutput> GetPositionForEdit(Guid Id)
        {
            var position = await _positionRepository.GetAsync(Id);

            return new GetPositionForEditOutput
            {
                Position = ObjectMapper.Map<Positions.Position, CreateOrEditPositionDto>(position)
            };
        }

        public async Task CreateOrEdit(CreateOrEditPositionDto input)
        {
           if (input.Id == Guid.Empty  || input.Id == null)
            {
                await Create(input);
            } else
            {
                await Update(input);
            }
        }

        [Authorize(SmartConcretePermissions.Positions.Create)]
        protected virtual async Task Create(CreateOrEditPositionDto input)
        {
            var entity = ObjectMapper.Map<CreateOrEditPositionDto,Position>(input);
            await _positionRepository.InsertAsync(entity, autoSave: true);
        }

        [Authorize(SmartConcretePermissions.Positions.Edit)]
        protected virtual async Task Update(CreateOrEditPositionDto input)
        {
            var entity = await _positionRepository.GetAsync(input.Id.Value);
            ObjectMapper.Map(input, entity);
            await _positionRepository.UpdateAsync(entity, autoSave: true);
        }

        [Authorize(SmartConcretePermissions.Positions.Delete)]
        public async Task DeleteAsync(Guid Id)
        {
            await _positionRepository.DeleteAsync(Id);
        }
    }
}
