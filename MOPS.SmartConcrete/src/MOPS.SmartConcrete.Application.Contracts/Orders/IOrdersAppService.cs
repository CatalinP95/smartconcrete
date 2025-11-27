using MOPS.SmartConcrete.ClientLists.Dtos;
using MOPS.SmartConcrete.Mentions.Dtos;
using MOPS.SmartConcrete.Orders.Dtos;
using MOPS.SmartConcrete.OrderXStations.Dtos;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;



namespace MOPS.SmartConcrete.Orders
{
    public interface IOrdersAppService : IApplicationService
    {
        Task<ResponseOrder> GetAll(GetAllOrdersInput input);

        Task<GetOrderForEditOutput> GetOrderForView(Guid input);

        Task<GetOrderForEditOutput> GetOrderForEdit(Guid input);

        Task<ResponseOrderId> CreateOrEdit(CreateOrEditOrderDto input);

        Task Delete(Guid input);


        Task<List<ClientListDto>> GetAllCompanyForTableDropdown();

        Task<List<OrderCompanyAddressLookupTableDto>> GetAllCompanyAddressForTableDropdown();

        Task<List<OrderProductLookupTableDto>> GetAllProductForTableDropdown();

        Task<List<MentionDto>> GetMentionByStation(Guid stationId);



    }
}