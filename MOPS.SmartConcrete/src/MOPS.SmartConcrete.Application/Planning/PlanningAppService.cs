using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using MOPS.SmartConcrete.Agents;
using MOPS.SmartConcrete.OrderConstraints;
using MOPS.SmartConcrete.Permissions;
using MOPS.SmartConcrete.Planning.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;

namespace MOPS.SmartConcrete.Planning
{
    [Authorize(SmartConcretePermissions.Orders.Default)]
    public class PlanningAppService : ApplicationService, IPlanningAppService
    {
        private readonly AgentAnalysisService _analysis;
        private readonly PlanningAgentClient _client;
        private readonly CapacityProvider _capacity;
        private readonly IRepository<OrderConstraint, Guid> _constraintRepository;
        private readonly IConfiguration _configuration;

        public PlanningAppService(AgentAnalysisService analysis, PlanningAgentClient client, CapacityProvider capacity,
            IRepository<OrderConstraint, Guid> constraintRepository, IConfiguration configuration)
        {
            _analysis = analysis;
            _client = client;
            _capacity = capacity;
            _constraintRepository = constraintRepository;
            _configuration = configuration;
        }

        public Task<CapacitySettingsDto> GetCapacity() => _capacity.GetAsync();

        // planul pe zilele următoare, calculat în Python
        public async Task<LookaheadDto> GetLookahead(GetLookaheadInput input)
        {
            var from = (input.From ?? Clock.Now).Date;
            var days = Math.Clamp(input.Days <= 0 ? _configuration.GetValue("Planning:LookaheadDays", 7) : input.Days, 1, 21);
            var capacity = await _capacity.GetAsync();
            var orders = await _analysis.GetOpenOrdersAsync(from);
            var dto = new LookaheadDto { From = from, Capacity = capacity, OpenOrders = orders.Count };
            dto.Negotiating = (int)await _constraintRepository.CountAsync(c => c.State == OrderConstraintStates.Negotiating);

            var call = await _client.LookaheadAsync(new LookaheadRequestJson(
                from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), days,
                await _analysis.BuildAgentOrdersAsync(orders), CapacityProvider.ToJson(capacity)));
            dto.AgentServiceOnline = call.Success;
            if (!call.Success || call.Value == null)
            {
                dto.Error = call.Error;
                return dto;
            }
            dto.Days = call.Value.Days.Select(d => new DayPlanDto
            {
                Date = d.Date, Weekday = d.Weekday, Orders = d.Orders, VolumeM3 = d.VolumeM3, MaxLoadPct = d.MaxLoadPct, Conflicts = d.Conflicts,
                Stations = d.Stations.Select(s => new StationDayDto
                {
                    Station = s.Station, CapacityM3 = s.CapacityM3,
                    Slots = s.Slots.Select(x => new SlotLoadDto
                    {
                        Time = x.Time, LoadM3 = x.LoadM3, CapacityM3 = x.CapacityM3, PumpsUsed = x.PumpsUsed, TrucksUsed = x.TrucksUsed,
                        Orders = x.Orders, Status = x.Status,
                    }).ToList(),
                }).ToList(),
            }).ToList();
            return dto;
        }
    }
}
