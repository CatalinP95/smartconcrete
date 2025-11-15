using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using MOPS.SmartConcrete.Stations.Dtos;
using MOPS.SmartConcrete.Permissions;

namespace MOPS.SmartConcrete.Stations
{
    [Authorize(SmartConcretePermissions.Stations.Default)]
    public class StationsAppService : ApplicationService, IStationsAppService
    {
        private readonly IRepository<Station, Guid> _stationRepository;

        public StationsAppService(IRepository<Station, Guid> stationRepository)
        {
            _stationRepository = stationRepository;
        }

        public async Task<PagedResultDto<GetStationForViewDto>> GetAll()
        {
            var query = await _stationRepository.GetQueryableAsync();



            var totalCount = await AsyncExecuter.CountAsync(query);

            var items = await AsyncExecuter.ToListAsync(query);

            var dtos = items.Select(x => new GetStationForViewDto
            {
                Station = ObjectMapper.Map<Station, StationDto>(x)
            }).ToList();

            return new PagedResultDto<GetStationForViewDto>(totalCount, dtos);
        }

        public async Task<GetStationForViewDto> GetStationForView(Guid id)
        {
            var station = await _stationRepository.GetAsync(id);
            return new GetStationForViewDto
            {
                Station = ObjectMapper.Map<Station, StationDto>(station)
            };
        }

        [Authorize(SmartConcretePermissions.Stations.Edit)]
        public async Task<GetStationForEditOutput> GetStationForEdit(Guid Id)
        {
            var station = await _stationRepository.GetAsync(Id);
            return new GetStationForEditOutput
            {
                Station = ObjectMapper.Map<Station, CreateOrEditStationDto>(station)
            };
        }

        public async Task CreateOrEdit(CreateOrEditStationDto input)
        {
           if (input.Id == Guid.Empty  || input.Id == null)
            {
                await Create(input);
            } else
            {
                await Update(input);
            }
        }

        [Authorize(SmartConcretePermissions.Stations.Create)]
        protected virtual async Task Create(CreateOrEditStationDto input)
        {
            var station = ObjectMapper.Map<CreateOrEditStationDto, Station>(input);
            await _stationRepository.InsertAsync(station, autoSave: true);
        }

        [Authorize(SmartConcretePermissions.Stations.Edit)]
        protected virtual async Task Update(CreateOrEditStationDto input)
        {
            var station = await _stationRepository.GetAsync(input.Id.Value);
            ObjectMapper.Map(input, station);
            await _stationRepository.UpdateAsync(station, autoSave: true);
        }

        [Authorize(SmartConcretePermissions.Stations.Delete)]
        public async Task DeleteAsync(Guid Id)
        {
            await _stationRepository.DeleteAsync(Id);
        }
    }
}
