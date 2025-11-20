using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;

using MOPS.SmartConcrete.Series.Dtos;
using Volo.Abp.Application.Services;
using System.Collections.Generic;

namespace MOPS.SmartConcrete.Series
{
    public interface ISeriesAppService : IApplicationService
    {
        Task<PagedResultDto<GetSerieForViewDto>> GetAll();

        Task<GetSerieForViewDto> GetSerieForView(Guid Id);

        Task<GetSerieForEditOutput> GetSerieForEdit(Guid Id);

        Task CreateOrEdit(CreateOrEditSerieDto input);

        Task DeleteAsync(Guid Id);



        Task<List<SerieStationLookupTableDto>> GetAllStationForTableDropdown();

    }
}