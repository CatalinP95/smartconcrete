using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;

using MOPS.SmartConcrete.Stations.Dtos;
using Volo.Abp.Application.Services;

namespace MOPS.SmartConcrete.Stations
{
    public interface IStationsAppService : IApplicationService
    {
        Task<PagedResultDto<GetStationForViewDto>> GetAll();

        Task<GetStationForViewDto> GetStationForView(Guid Id);

        Task<GetStationForEditOutput> GetStationForEdit(Guid Id);

        Task CreateOrEdit(CreateOrEditStationDto input);

        Task DeleteAsync(Guid Id);

   

    }
}