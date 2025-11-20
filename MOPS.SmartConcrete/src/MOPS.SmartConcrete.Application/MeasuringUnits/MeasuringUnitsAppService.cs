using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Entities;
using MOPS.SmartConcrete.MeasuringUnits.Dtos;
using MOPS.SmartConcrete.Permissions;

namespace MOPS.SmartConcrete.MeasuringUnits
{
    [Authorize(SmartConcretePermissions.MeasuringUnits.Default)]
    public class MeasuringUnitsAppService : ApplicationService, IMeasuringUnitsAppService
    {
        private readonly IRepository<MeasuringUnit, Guid> _measuringUnitRepository;

        public MeasuringUnitsAppService(IRepository<MeasuringUnit, Guid> measuringUnitRepository)
        {
            _measuringUnitRepository = measuringUnitRepository;
        }

        public async Task<PagedResultDto<GetMeasuringUnitForViewDto>> GetAll()
        {
            var query = await _measuringUnitRepository.GetQueryableAsync();


            var totalCount = await AsyncExecuter.CountAsync(query);

            var items = await AsyncExecuter.ToListAsync(query);

            var dtos = items.Select(x => new GetMeasuringUnitForViewDto
            {
                MeasuringUnit = ObjectMapper.Map<MeasuringUnit, MeasuringUnitDto>(x)
            }).ToList();

            return new PagedResultDto<GetMeasuringUnitForViewDto>(totalCount, dtos);
        }

        public async Task<GetMeasuringUnitForViewDto> GetMeasuringUnitForView(Guid id)
        {
            var unit = await _measuringUnitRepository.GetAsync(id);
            return new GetMeasuringUnitForViewDto
            {
                MeasuringUnit = ObjectMapper.Map<MeasuringUnit, MeasuringUnitDto>(unit)
            };
        }

        [Authorize(SmartConcretePermissions.MeasuringUnits.Edit)]
        public async Task<GetMeasuringUnitForEditOutput> GetMeasuringUnitForEdit(Guid Id)
        {
            var unit = await _measuringUnitRepository.GetAsync(Id);
            return new GetMeasuringUnitForEditOutput
            {
                MeasuringUnit = ObjectMapper.Map<MeasuringUnit, CreateOrEditMeasuringUnitDto>(unit)
            };
        }

        [Authorize(SmartConcretePermissions.MeasuringUnits.Create)]
        public async Task Create(CreateOrEditMeasuringUnitDto input)
        {
            var entity = ObjectMapper.Map<CreateOrEditMeasuringUnitDto, MeasuringUnit>(input);
            await _measuringUnitRepository.InsertAsync(entity, autoSave: true);
        }

        [Authorize(SmartConcretePermissions.MeasuringUnits.Edit)]
        public async Task Update(CreateOrEditMeasuringUnitDto input)
        {
            var entity = await _measuringUnitRepository.GetAsync(input.Id.Value);
            ObjectMapper.Map(input, entity);
            await _measuringUnitRepository.UpdateAsync(entity, autoSave: true);
        }

        public async Task CreateOrEdit(CreateOrEditMeasuringUnitDto input)
        {
            if (input.Id == null || input.Id == Guid.Empty)
                await Create(input);
            else
                await Update(input);
        }

        [Authorize(SmartConcretePermissions.MeasuringUnits.Delete)]
        public async Task DeleteAsync(Guid Id)
        {
            await _measuringUnitRepository.DeleteAsync(Id);
        }
    }
}
