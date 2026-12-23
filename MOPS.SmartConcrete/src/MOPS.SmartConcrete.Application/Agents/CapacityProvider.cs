using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using MOPS.SmartConcrete.Planning.Dtos;
using MOPS.SmartConcrete.Stations;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;

namespace MOPS.SmartConcrete.Agents
{
    // capacitatea stației din appsettings (Planning) + stațiile din DB
    public class CapacityProvider : ITransientDependency
    {
        private readonly IConfiguration _configuration;
        private readonly IRepository<Station, System.Guid> _stationRepository;

        public CapacityProvider(IConfiguration configuration, IRepository<Station, System.Guid> stationRepository)
        {
            _configuration = configuration;
            _stationRepository = stationRepository;
        }

        public bool Enabled => _configuration.GetValue("Planning:Enabled", true);

        public async Task<CapacitySettingsDto> GetAsync()
        {
            var section = _configuration.GetSection("Planning");
            var dto = new CapacitySettingsDto
            {
                WorkStart = section["WorkStart"] ?? "06:00",
                WorkEnd = section["WorkEnd"] ?? "18:00",
                SlotMinutes = section.GetValue("SlotMinutes", 60),
                DefaultStationCapacityM3 = section.GetValue("DefaultStationCapacityM3", 40m),
                TruckCount = section.GetValue("TruckCount", 8),
                TruckCapacityM3 = section.GetValue("TruckCapacityM3", 8m),
                TruckCycleMinutes = section.GetValue("TruckCycleMinutes", 60),
                PumpCount = section.GetValue("PumpCount", 2),
                PourRateM3PerHour = section.GetValue("PourRateM3PerHour", 20m),
                SearchDays = section.GetValue("SearchDays", 3),
                MaxAlternatives = section.GetValue("MaxAlternatives", 3),
            };
            var configured = section.GetSection("Stations").GetChildren()
                .Select(c => new StationCapacityDto { Code = c["Code"] ?? "", HourlyCapacityM3 = c.GetValue("HourlyCapacityM3", dto.DefaultStationCapacityM3) })
                .Where(s => !string.IsNullOrWhiteSpace(s.Code))
                .ToList();
            if (configured.Count > 0)
            {
                dto.Stations = configured;
            }
            else
            {
                var stations = await _stationRepository.GetListAsync();
                dto.Stations = stations.OrderBy(s => s.CreationTime)
                    .Select(s => new StationCapacityDto { Code = s.Code, HourlyCapacityM3 = dto.DefaultStationCapacityM3 })
                    .ToList();
            }
            return dto;
        }

        internal static AgentCapacityModel ToJson(CapacitySettingsDto c) => new(
            c.WorkStart, c.WorkEnd, c.SlotMinutes,
            c.Stations.Select(s => new AgentStationCapacity(s.Code, s.HourlyCapacityM3)).ToList(),
            c.DefaultStationCapacityM3, c.TruckCount, c.TruckCapacityM3, c.TruckCycleMinutes, c.PumpCount,
            c.PourRateM3PerHour, c.SearchDays, c.MaxAlternatives);

        internal static CapacitySettingsDto FromJson(AgentCapacityModel c) => new()
        {
            WorkStart = c.WorkStart, WorkEnd = c.WorkEnd, SlotMinutes = c.SlotMinutes,
            Stations = c.Stations.Select(s => new StationCapacityDto { Code = s.Code, HourlyCapacityM3 = s.HourlyCapacityM3 }).ToList(),
            DefaultStationCapacityM3 = c.DefaultStationCapacityM3, TruckCount = c.TruckCount, TruckCapacityM3 = c.TruckCapacityM3,
            TruckCycleMinutes = c.TruckCycleMinutes, PumpCount = c.PumpCount, PourRateM3PerHour = c.PourRateM3PerHour,
            SearchDays = c.SearchDays, MaxAlternatives = c.MaxAlternatives,
        };
    }
}
