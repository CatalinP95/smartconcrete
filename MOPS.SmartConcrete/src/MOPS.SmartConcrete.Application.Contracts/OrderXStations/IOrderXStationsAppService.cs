using System;
using System.Threading.Tasks;
using System.Collections.Generic;
using Volo.Abp.Application.Services;
using MOPS.SmartConcrete.OrderXStations.Dtos;
using Volo.Abp.Application.Dtos;
using MOPS.SmartConcrete.Orders.Dtos;


namespace MOPS.SmartConcrete.OrderXStations
{
    public interface IOrderXStationsAppService : IApplicationService
    {
        Task<PagedResultDto<GetOrderXStationForViewDto>> GetAll();

        Task<GetOrderXStationForViewDto> GetOrderXStationForView(Guid id);

        Task<GetOrderXStationForEditOutput> GetOrderXStationForEdit(Guid input);

        Task<ResponseOrderId> CreateOrEdit(CreateOrEditOrderXStationDto input);

        Task DeleteAsync(Guid input);

        Task<List<OrderXStationOrderLookupTableDto>> GetAllOrderForTableDropdown();

        Task<List<OrderXStationStationLookupTableDto>> GetAllStationForTableDropdown();

    }
}