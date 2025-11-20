using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;

using MOPS.SmartConcrete.Positions.Dtos;
using Volo.Abp.Application.Services;

namespace MOPS.SmartConcrete.Positions
{
    public interface IPositionsAppService : IApplicationService
    {
        Task<PagedResultDto<GetPositionForViewDto>> GetAll();

        Task<GetPositionForViewDto> GetPositionForView(Guid Id);

        Task<GetPositionForEditOutput> GetPositionForEdit(Guid Id);

        Task CreateOrEdit(CreateOrEditPositionDto input);

        Task DeleteAsync(Guid Id);



    }
}