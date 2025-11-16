using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using MOPS.SmartConcrete.Partners.Dtos;
using MOPS.SmartConcrete.Permissions;


namespace MOPS.SmartConcrete.Partners
{
    [Authorize(SmartConcretePermissions.Partners.Default)]
    public class PartnersAppService : ApplicationService, IPartnersAppService
    {
        private readonly IRepository<Partner, Guid> _partnerRepository;

        public PartnersAppService(IRepository<Partner, Guid> partnerRepository)
        {
            _partnerRepository = partnerRepository;
        }

        public async Task<PagedResultDto<GetPartnerForViewDto>> GetAll()
        {
            var query = await _partnerRepository.GetQueryableAsync();



            var totalCount = await AsyncExecuter.CountAsync(query);

            var items = await AsyncExecuter.ToListAsync(
                query
            );

            var dtos = items.Select(x => new GetPartnerForViewDto
            {
                Partner = ObjectMapper.Map<Partner,PartnerDto>(x)
            }).ToList();

            return new PagedResultDto<GetPartnerForViewDto>(totalCount, dtos);
        }

        public async Task<GetPartnerForViewDto> GetPartnerForView(Guid id)
        {
            var partner = await _partnerRepository.GetAsync(id);

            return new GetPartnerForViewDto
            {
                Partner = ObjectMapper.Map<Partner,PartnerDto>(partner)
            };
        }

        [Authorize(SmartConcretePermissions.Partners.Edit)]
        public async Task<GetPartnerForEditOutput> GetPartnerForEdit(Guid Id)
        {
            var partner = await _partnerRepository.GetAsync(Id);

            return new GetPartnerForEditOutput
            {
                Partner = ObjectMapper.Map<Partner,CreateOrEditPartnerDto>(partner)
            };
        }

        public async Task CreateOrEdit(CreateOrEditPartnerDto input)
        {
            if (input.Id == Guid.Empty || input.Id == null)
            {
                await Create(input);
            } else
            {
                await Update(input);
            }
        }

        [Authorize(SmartConcretePermissions.Partners.Create)]
        protected virtual async Task Create(CreateOrEditPartnerDto input)
        {
            var entity = ObjectMapper.Map<CreateOrEditPartnerDto,Partner>(input);
            await _partnerRepository.InsertAsync(entity, autoSave: true);
        }

        [Authorize(SmartConcretePermissions.Partners.Edit)]
        protected virtual async Task Update(CreateOrEditPartnerDto input)
        {
            var entity = await _partnerRepository.GetAsync(input.Id.Value);
            ObjectMapper.Map(input, entity);
            await _partnerRepository.UpdateAsync(entity, autoSave: true);
        }

        [Authorize(SmartConcretePermissions.Partners.Delete)]
        public async Task DeleteAsync(Guid Id)
        {
            await _partnerRepository.DeleteAsync(Id);
        }
    }
}
