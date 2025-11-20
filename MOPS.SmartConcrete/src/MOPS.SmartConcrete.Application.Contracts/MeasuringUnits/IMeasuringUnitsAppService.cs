using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using System;

using MOPS.SmartConcrete.MeasuringUnits.Dtos;
using Volo.Abp.Application.Services;

using System.Collections.Generic;

namespace MOPS.SmartConcrete.MeasuringUnits
{
    public interface IMeasuringUnitsAppService : IApplicationService
    {
        Task<PagedResultDto<GetMeasuringUnitForViewDto>> GetAll();

        Task<GetMeasuringUnitForViewDto> GetMeasuringUnitForView(Guid Id);

        Task<GetMeasuringUnitForEditOutput> GetMeasuringUnitForEdit(Guid Id);


        Task CreateOrEdit(CreateOrEditMeasuringUnitDto input);

        Task DeleteAsync(Guid Id);

    }
}