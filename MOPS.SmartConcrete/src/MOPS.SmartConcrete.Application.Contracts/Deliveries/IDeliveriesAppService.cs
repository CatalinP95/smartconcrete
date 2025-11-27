


using MOPS.SmartConcrete.Deliveries.Dtos;
using MOPS.SmartConcrete.Orders.Dtos;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace MOPS.SmartConcrete.Deliveries
{
    public interface IDeliveriesAppService : IApplicationService
    {
        Task<PagedResultDto<GetDeliveryForViewDto>> GetAll(GetAllDeliveriesInput input);

        Task<GetDeliveryForViewDto> GetDeliveryForView(Guid id);

        Task<GetDeliveryForEditOutput> GetDeliveryForEdit(Guid id);

        Task<ResponseOrderId> CreateOrEdit(CreateOrEditDeliveryDto input);

        Task Delete(Guid id);


        Task<List<DeliveryCompanyLookupTableDto>> GetAllCompanyForTableDropdown();

        Task<List<DeliveryProductLookupTableDto>> GetAllProductForTableDropdown();


        Task<List<DeliveryOrderLookupTableDto>> GetAllOrderForTableDropdown();

    }
}