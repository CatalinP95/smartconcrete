using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;

using MOPS.SmartConcrete.NomenclatureCities.Dtos;
using Volo.Abp.Application.Services;
using System.Collections.Generic;

namespace MOPS.SmartConcrete.NomenclatureCities
{
    public interface INomenclatureCitiesAppService : IApplicationService
    {
        Task<List<NomenclatureCityDto>> GetAllByDistrict(Guid? DistrictId);
        Task<List<NomenclatureCityDto>> GetAll();

        Task<GetNomenclatureCityForViewDto> GetNomenclatureCityForView(Guid Id);

        Task<GetNomenclatureCityForEditOutput> GetNomenclatureCityForEdit(Guid Id);

        Task CreateOrEdit(CreateOrEditNomenclatureCityDto input);

        Task DeleteAsync(Guid Id);

    }
}