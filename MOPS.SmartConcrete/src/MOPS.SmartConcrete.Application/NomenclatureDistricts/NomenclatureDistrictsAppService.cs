using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using MOPS.SmartConcrete.NomenclatureDistricts.Dtos;
using MOPS.SmartConcrete.Permissions;

namespace MOPS.SmartConcrete.NomenclatureDistricts
{
    [Authorize(SmartConcretePermissions.NomenclatureDistricts.Default)]
    public class NomenclatureDistrictsAppService : ApplicationService, INomenclatureDistrictsAppService
    {
        private readonly IRepository<NomenclatureDistrict, Guid> _nomenclatureDistrictRepository;

        public NomenclatureDistrictsAppService(IRepository<NomenclatureDistrict, Guid> nomenclatureDistrictRepository)
        {
            _nomenclatureDistrictRepository = nomenclatureDistrictRepository;
        }

        public async Task<List<NomenclatureDistrictDto>> GetAll()
        {
            var query = await _nomenclatureDistrictRepository.GetQueryableAsync();

            var list = await AsyncExecuter.ToListAsync(
                query.Select(x => new NomenclatureDistrictDto
                {
                    Id = x.Id,
                    cod =x.cod,
                    denumire = x.denumire,
                    auto = x.auto,
                    ordine = x.ordine
                })
            );

            return list.OrderBy(x => x.ordine).ToList();
        }

        public async Task<GetNomenclatureDistrictForViewDto> GetNomenclatureDistrictForView(Guid id)
        {
            var entity = await _nomenclatureDistrictRepository.GetAsync(id);

            return new GetNomenclatureDistrictForViewDto
            {
                NomenclatureDistrict = ObjectMapper.Map<NomenclatureDistrict,NomenclatureDistrictDto>(entity)
            };
        }

        [Authorize(SmartConcretePermissions.NomenclatureDistricts.Edit)]
        public async Task<GetNomenclatureDistrictForEditOutput> GetNomenclatureDistrictForEdit(Guid Id)
        {
            var entity = await _nomenclatureDistrictRepository.GetAsync(Id);

            return new GetNomenclatureDistrictForEditOutput
            {
                NomenclatureDistrict = ObjectMapper.Map<NomenclatureDistrict,CreateOrEditNomenclatureDistrictDto>(entity)
            };
        }

        public async Task CreateOrEdit(CreateOrEditNomenclatureDistrictDto input)
        {
           if (input.Id == Guid.Empty  || input.Id == null)
            {
                await Create(input);
            } else
            {
                await Update(input);
            }
        }

        [Authorize(SmartConcretePermissions.NomenclatureDistricts.Create)]
        protected virtual async Task Create(CreateOrEditNomenclatureDistrictDto input)
        {
            var entity = ObjectMapper.Map<CreateOrEditNomenclatureDistrictDto,NomenclatureDistrict>(input);
            await _nomenclatureDistrictRepository.InsertAsync(entity, autoSave: true);
        }

        [Authorize(SmartConcretePermissions.NomenclatureDistricts.Edit)]
        protected virtual async Task Update(CreateOrEditNomenclatureDistrictDto input)
        {
            var entity = await _nomenclatureDistrictRepository.GetAsync(input.Id.Value);
            ObjectMapper.Map(input, entity);
            await _nomenclatureDistrictRepository.UpdateAsync(entity, autoSave: true);
        }

        [Authorize(SmartConcretePermissions.NomenclatureDistricts.Delete)]
        public async Task DeleteAsync(Guid Id)
        {
            await _nomenclatureDistrictRepository.DeleteAsync(Id);
        }
    }
}
