using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using MOPS.SmartConcrete.Series.Dtos;
using MOPS.SmartConcrete.Permissions;
using MOPS.SmartConcrete.Stations;

namespace MOPS.SmartConcrete.Series
{
    [Authorize(SmartConcretePermissions.Series.Default)]
    public class SeriesAppService : ApplicationService, ISeriesAppService
    {
        private readonly IRepository<Serie, Guid> _serieRepository;
        private readonly IRepository<Station, Guid> _stationRepository;

        public SeriesAppService(
            IRepository<Serie, Guid> serieRepository,
            IRepository<Station, Guid> stationRepository)
        {
            _serieRepository = serieRepository;
            _stationRepository = stationRepository;
        }

        public async Task<PagedResultDto<GetSerieForViewDto>> GetAll()
        {
            var query = await _serieRepository.GetQueryableAsync();

        

            var totalCount = await AsyncExecuter.CountAsync(query);

            var items = await AsyncExecuter.ToListAsync(query);

            var dtos = new List<GetSerieForViewDto>();
            foreach (var x in items)
            {
                var station = x.StationId.HasValue
                    ? await _stationRepository.FindAsync(x.StationId.Value)
                    : null;

                dtos.Add(new GetSerieForViewDto
                {
                    Serie = ObjectMapper.Map<Serie, SerieDto>(x),
                    StationName = station != null ? station.Name : string.Empty
                });
            }

            return new PagedResultDto<GetSerieForViewDto>(totalCount, dtos);
        }

        public async Task<GetSerieForViewDto> GetSerieForView(Guid id)
        {
            var serie = await _serieRepository.GetAsync(id);
            var station = serie.StationId.HasValue
                ? await _stationRepository.FindAsync(serie.StationId.Value)
                : null;

            return new GetSerieForViewDto
            {
                Serie = ObjectMapper.Map<Serie, SerieDto>(serie),
                StationName = station != null ? station.Name : string.Empty
            };
        }

        [Authorize(SmartConcretePermissions.Series.Edit)]
        public async Task<GetSerieForEditOutput> GetSerieForEdit(Guid Id)
        {
            var serie = await _serieRepository.GetAsync(Id);
            var station = serie.StationId.HasValue
                ? await _stationRepository.FindAsync(serie.StationId.Value)
                : null;

            return new GetSerieForEditOutput
            {
                Serie = ObjectMapper.Map<Serie, CreateOrEditSerieDto>(serie),
                StationName = station != null ? station.Name : string.Empty
            };
        }

        [Authorize(SmartConcretePermissions.Series.Create)]
        protected virtual async Task Create(CreateOrEditSerieDto input)
        {
            var serie = ObjectMapper.Map<CreateOrEditSerieDto, Serie>(input);
            await _serieRepository.InsertAsync(serie, autoSave: true);
        }

        [Authorize(SmartConcretePermissions.Series.Edit)]
        protected virtual async Task Update(CreateOrEditSerieDto input)
        {
            var serie = await _serieRepository.GetAsync(input.Id.Value);
            ObjectMapper.Map(input, serie);
            await _serieRepository.UpdateAsync(serie, autoSave: true);
        }

        [Authorize(SmartConcretePermissions.Series.Delete)]
        public async Task DeleteAsync(Guid Id)
        {
            await _serieRepository.DeleteAsync(Id);
        }

        [Authorize(SmartConcretePermissions.Series.Default)]
        public async Task<List<SerieStationLookupTableDto>> GetAllStationForTableDropdown()
        {
            var query = await _stationRepository.GetQueryableAsync();

            return await AsyncExecuter.ToListAsync(
                query.Select(x => new SerieStationLookupTableDto
                {
                    Id = x.Id,
                    DisplayName = x.Name ?? string.Empty
                })
            );
        }

        public async Task CreateOrEdit(CreateOrEditSerieDto input)
        {
           if (input.Id == Guid.Empty  || input.Id == null)
                await Create(input);
            else
                await Update(input);
        }
    }
}
