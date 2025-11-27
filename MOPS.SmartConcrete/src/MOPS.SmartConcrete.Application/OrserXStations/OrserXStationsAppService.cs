using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Entities;
using MOPS.SmartConcrete.OrderXStations.Dtos;
using MOPS.SmartConcrete.Permissions;
using MOPS.SmartConcrete.Orders;
using MOPS.SmartConcrete.Stations;
using Volo.Abp.ObjectMapping;
using MOPS.SmartConcrete.ClientLists.Dtos;
using MOPS.SmartConcrete.Orders.Dtos;

namespace MOPS.SmartConcrete.OrderXStations
{
    [Authorize(SmartConcretePermissions.OrderXStations.Default)]
    public class OrderXStationsAppService : ApplicationService, IOrderXStationsAppService
    {
        private readonly IRepository<OrderXStation, Guid> _orderXStationRepository;
        private readonly IRepository<Order, Guid> _orderRepository;
        private readonly IRepository<Station, Guid> _stationRepository;

        public OrderXStationsAppService(
            IRepository<OrderXStation, Guid> orderXStationRepository,
            IRepository<Order, Guid> orderRepository,
            IRepository<Station, Guid> stationRepository)
        {
            _orderXStationRepository = orderXStationRepository;
            _orderRepository = orderRepository;
            _stationRepository = stationRepository;
        }

        public async Task<PagedResultDto<GetOrderXStationForViewDto>> GetAll()
        {
            var query = await _orderXStationRepository.WithDetailsAsync(x => x.OrderFk, x => x.StationFk);

            var totalCount = await AsyncExecuter.CountAsync(query);
            var list = await AsyncExecuter.ToListAsync(query);

            var dtos = list.Select(x => new GetOrderXStationForViewDto
            {
                OrderXStation = ObjectMapper.Map<OrderXStation, OrderXStationDto>(x),
                OrderOrderCode = x.OrderFk?.OrderCode ?? "",
                StationName = x.StationFk?.Name ?? ""
            }).ToList();

            return new PagedResultDto<GetOrderXStationForViewDto>(totalCount, dtos);
        }

        public async Task<GetOrderXStationForViewDto> GetOrderXStationForView(Guid id)
        {
            var query = await _orderXStationRepository.WithDetailsAsync(x => x.OrderFk, x => x.StationFk);
            var entity = await AsyncExecuter.FirstOrDefaultAsync(query.Where(x => x.Id == id));

            if (entity == null)
                throw new EntityNotFoundException(typeof(OrderXStation), id);

            return new GetOrderXStationForViewDto
            {
                OrderXStation = ObjectMapper.Map<OrderXStation, OrderXStationDto>(entity),
                OrderOrderCode = entity.OrderFk?.OrderCode ?? "",
                StationName = entity.StationFk?.Name ?? ""
            };
        }

        [Authorize(SmartConcretePermissions.OrderXStations.Edit)]
        public async Task<GetOrderXStationForEditOutput> GetOrderXStationForEdit(Guid id)
        {
            var query = await _orderXStationRepository.WithDetailsAsync(x => x.OrderFk, x => x.StationFk);
            var entity = await AsyncExecuter.FirstOrDefaultAsync(query.Where(x => x.Id == id));

            if (entity == null)
                throw new EntityNotFoundException(typeof(OrderXStation), id);

            var dto = ObjectMapper.Map<OrderXStation, CreateOrEditOrderXStationDto>(entity);

            return new GetOrderXStationForEditOutput
            {
                OrderXStation = dto,
                OrderOrderCode = entity.OrderFk?.OrderCode ?? "",
                StationName = entity.StationFk?.Name ?? ""
            };
        }
  

        public async Task<ResponseOrderId> CreateOrEdit(CreateOrEditOrderXStationDto input)
        {
            if (input.Id == null || input.Id == Guid.Empty)
                return await Create(input);
            else
                return await Update(input);
        }

        [Authorize(SmartConcretePermissions.OrderXStations.Create)]
        protected async Task<ResponseOrderId> Create(CreateOrEditOrderXStationDto input)
        {
            var result = new ResponseOrderId();

            var entity = ObjectMapper.Map<CreateOrEditOrderXStationDto, OrderXStation>(input);
            await _orderXStationRepository.InsertAsync(entity, autoSave: true);

            result.success = true;
            return result;
        }

        [Authorize(SmartConcretePermissions.OrderXStations.Edit)]
        protected async Task<ResponseOrderId> Update(CreateOrEditOrderXStationDto input)
        {
            var result = new ResponseOrderId();

            var entity = await _orderXStationRepository.GetAsync(input.Id.Value);
            ObjectMapper.Map(input, entity);
            await _orderXStationRepository.UpdateAsync(entity, autoSave: true);

            result.success = true;
            return result;
        }

        [Authorize(SmartConcretePermissions.OrderXStations.Delete)]
        public async Task DeleteAsync(Guid id)
        {
            await _orderXStationRepository.DeleteAsync(id);
        }

        [Authorize(SmartConcretePermissions.OrderXStations.Default)]
        public async Task<List<OrderXStationOrderLookupTableDto>> GetAllOrderForTableDropdown()
        {
            var orders = await _orderRepository.GetQueryableAsync();
            var list = await AsyncExecuter.ToListAsync(orders);

            return list.Select(o => new OrderXStationOrderLookupTableDto
            {
                Id = o.Id,
                DisplayName = o.OrderCode ?? ""
            }).ToList();
        }

        [Authorize(SmartConcretePermissions.OrderXStations.Default)]
        public async Task<List<OrderXStationStationLookupTableDto>> GetAllStationForTableDropdown()
        {
            var stations = await _stationRepository.GetQueryableAsync();
            var list = await AsyncExecuter.ToListAsync(stations);

            return list.Select(s => new OrderXStationStationLookupTableDto
            {
                Id = s.Id,
                DisplayName = s.Name ?? ""
            }).ToList();
        }

       
    }

}
