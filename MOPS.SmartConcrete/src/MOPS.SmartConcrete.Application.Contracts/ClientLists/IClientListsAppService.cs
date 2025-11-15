using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using System.Collections.Generic;
using Volo.Abp.Application.Services;
using MOPS.SmartConcrete.ClientLists.Dtos;
using MOPS.SmartConcrete.Products.Dtos;

namespace MOPS.SmartConcrete.ClientLists
{
    public interface IClientListsAppService : IApplicationService
    {
        Task<List<GetClientListForViewDto>> GetAll();

        Task<GetClientListForEditOutput> GetClientListForEdit(Guid Id);

        Task<Response> CreateOrEdit(CreateOrEditClientListDto input);

        Task DeleteAsync(Guid Id);

        Task<List<ClientListPartnerLookupTableDto>> GetAllPartnerForTableDropdown();


        Task<List<ProductLookupTableDto>> GetAllProductForTableDropdown();
    }
}