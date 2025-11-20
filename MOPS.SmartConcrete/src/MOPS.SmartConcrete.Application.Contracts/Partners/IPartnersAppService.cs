using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;

using MOPS.SmartConcrete.Partners.Dtos;
using Volo.Abp.Application.Services;

namespace MOPS.SmartConcrete.Partners
{
    public interface IPartnersAppService : IApplicationService
    {
        Task<PagedResultDto<GetPartnerForViewDto>> GetAll();

        Task<GetPartnerForEditOutput> GetPartnerForEdit(Guid Id);

        Task CreateOrEdit(CreateOrEditPartnerDto input);

        Task DeleteAsync(Guid Id);
    }
}