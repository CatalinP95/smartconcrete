using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using MOPS.SmartConcrete.NomenclatureCities.Dtos;
using MOPS.SmartConcrete.NomenclatureDistricts.Dtos;
using MOPS.SmartConcrete.Permissions;
using MOPS.SmartConcrete.NomenclatureDistricts;

namespace MOPS.SmartConcrete.NomenclatureCities
{
    [Authorize(SmartConcretePermissions.NomenclatureCities.Default)]
    public class NomenclatureCitiesAppService : ApplicationService, INomenclatureCitiesAppService
    {
        private readonly IRepository<NomenclatureCity, Guid> _nomenclatureCityRepository;
        private readonly IRepository<NomenclatureDistrict, Guid> _nomenclatureDistrictRepository;

        public NomenclatureCitiesAppService(
            IRepository<NomenclatureCity, Guid> nomenclatureCityRepository,
            IRepository<NomenclatureDistrict, Guid> nomenclatureDistrictRepository)
        {
            _nomenclatureCityRepository = nomenclatureCityRepository;
            _nomenclatureDistrictRepository = nomenclatureDistrictRepository;
        }

        public async Task<List<NomenclatureCityDto>> GetAll()
        {
            var query = await _nomenclatureCityRepository.GetQueryableAsync();

            var list = await AsyncExecuter.ToListAsync(
                query.Select(x => new NomenclatureCityDto
                {
                    Id = x.Id,
                    denumire = x.denumire,
                    jud_cod = x.jud_cod,
                })
            );

            return list.OrderBy(x => x.denumire).ToList();
        }

        public async Task<List<NomenclatureCityDto>> GetAllByDistrict(Guid? districtId)
        {
            var query = await _nomenclatureCityRepository.GetQueryableAsync();

            var district = await _nomenclatureDistrictRepository.GetAsync(districtId.Value);
            query = query.Where(x => x.jud_cod == district.cod);

            var list = await AsyncExecuter.ToListAsync(
                query.Select(x => new NomenclatureCityDto
                {
                    Id = x.Id,
                    denumire = x.denumire,
                    jud_cod = x.jud_cod,
                })
            );

            return list.OrderBy(x => x.denumire).ToList();
        }

        public async Task<List<NomenclatureCityDto>> GetAllCitiesBySelectedDistrict(List<Guid> districtListId)
        {
            if (districtListId == null || districtListId.Count == 0)
                return new List<NomenclatureCityDto>();

            // Obține codurile districtelor
            var districts = await _nomenclatureDistrictRepository.GetQueryableAsync();
            var districtCodes = await AsyncExecuter.ToListAsync(
                districts.Where(d => districtListId.Contains(d.Id))
                         .Select(d => d.cod)
            );

            // Filtrarea orașelor după codurile districtelor
            var citiesQuery = await _nomenclatureCityRepository.GetQueryableAsync();
            citiesQuery = citiesQuery.Where(c => districtCodes.Contains(c.jud_cod));

            var list = await AsyncExecuter.ToListAsync(
                citiesQuery.Select(x => new NomenclatureCityDto
                {
                    Id = x.Id,
                    denumire = x.denumire,
                    jud_cod = x.jud_cod,
                })
            );

            return list.OrderBy(x => x.denumire).ToList();
        }


        public async Task<GetNomenclatureCityForViewDto> GetNomenclatureCityForView(Guid id)
        {
            var entity = await _nomenclatureCityRepository.GetAsync(id);

            return new GetNomenclatureCityForViewDto
            {
                NomenclatureCity = ObjectMapper.Map<NomenclatureCity,NomenclatureCityDto>(entity)
            };
        }

        [Authorize(SmartConcretePermissions.NomenclatureCities.Edit)]
        public async Task<GetNomenclatureCityForEditOutput> GetNomenclatureCityForEdit(Guid Id)
        {
            var entity = await _nomenclatureCityRepository.GetAsync(Id);

            return new GetNomenclatureCityForEditOutput
            {
                NomenclatureCity = ObjectMapper.Map<NomenclatureCity,CreateOrEditNomenclatureCityDto>(entity)
            };
        }

        public async Task CreateOrEdit(CreateOrEditNomenclatureCityDto input)
        {
           if (input.Id == Guid.Empty  || input.Id == null)
            {
                await Create(input);
            } else
            {
                await Update(input);
            }
        }

        [Authorize(SmartConcretePermissions.NomenclatureCities.Create)]
        protected virtual async Task Create(CreateOrEditNomenclatureCityDto input)
        {
            var entity = ObjectMapper.Map<CreateOrEditNomenclatureCityDto,NomenclatureCity>(input);
            await _nomenclatureCityRepository.InsertAsync(entity, autoSave: true);
        }

        [Authorize(SmartConcretePermissions.NomenclatureCities.Edit)]
        protected virtual async Task Update(CreateOrEditNomenclatureCityDto input)
        {
            var entity = await _nomenclatureCityRepository.GetAsync(input.Id.Value);
            ObjectMapper.Map(input, entity);
            await _nomenclatureCityRepository.UpdateAsync(entity, autoSave: true);
        }

        [Authorize(SmartConcretePermissions.NomenclatureCities.Delete)]
        public async Task DeleteAsync(Guid Id)
        {
            await _nomenclatureCityRepository.DeleteAsync(Id);
        }
    }
}
