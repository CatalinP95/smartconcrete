using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;

using MOPS.SmartConcrete.NomenclatureDistricts.Dtos;
using Volo.Abp.Application.Services;
using System.Collections.Generic;

namespace MOPS.SmartConcrete.NomenclatureDistricts
{
    public interface INomenclatureDistrictsAppService : IApplicationService
    {
        Task<List<NomenclatureDistrictDto>> GetAll();

        Task<GetNomenclatureDistrictForViewDto> GetNomenclatureDistrictForView(Guid Id);

        Task<GetNomenclatureDistrictForEditOutput> GetNomenclatureDistrictForEdit(Guid Id);

        Task CreateOrEdit(CreateOrEditNomenclatureDistrictDto input);

        Task DeleteAsync(Guid Id);



    }
}