using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using MOPS.SmartConcrete.Mentions.Dtos;
using MOPS.SmartConcrete.Permissions;
using MOPS.SmartConcrete.Stations;
using Volo.Abp.Domain.Entities;
using MOPS.SmartConcrete.ClientLists.Dtos;
using Volo.Abp.ObjectMapping;
using System.Collections;
using MOPS.SmartConcrete.Orders.Dtos;

namespace MOPS.SmartConcrete.Mentions
{
    [Authorize(SmartConcretePermissions.Mentions.Default)]
    public class MentionsAppService : ApplicationService, IMentionsAppService
    {
        private readonly IRepository<Mention, Guid> _mentionRepository;
        private readonly IRepository<Station, Guid> _lookupStationRepository;

        public MentionsAppService(
            IRepository<Mention, Guid> mentionRepository,
            IRepository<Station, Guid> lookupStationRepository)
        {
            _mentionRepository = mentionRepository;
            _lookupStationRepository = lookupStationRepository;
        }

        public async Task<PagedResultDto<GetMentionForViewDto>> GetAll()
        {
            var query = await _mentionRepository.WithDetailsAsync(x => x.StationFk);

            var totalCount = await AsyncExecuter.CountAsync(query);
            var list = await AsyncExecuter.ToListAsync(query);

            var dtos = list.Select(m => new GetMentionForViewDto
            {
                Mention = ObjectMapper.Map<Mention, MentionDto>(m),
                StationName = m.StationFk != null ? m.StationFk.Name : ""
            }).ToList();

            return new PagedResultDto<GetMentionForViewDto>(totalCount, dtos);
        }

        public async Task<GetMentionForViewDto> GetMentionForView(Guid id)
        {
            // Încarcă mențiunea împreună cu relația StationFk
            var query = await _mentionRepository.WithDetailsAsync(x => x.StationFk, x => x.Id == id);
            var mention = await AsyncExecuter.FirstOrDefaultAsync(query);

          

            // Maparea mențiunii
            var dto = ObjectMapper.Map<Mention, MentionDto>(mention);

            // Obține numele stației direct din relația încărcată
            string stationName = mention.StationFk?.Name ?? "";

            return new GetMentionForViewDto
            {
                Mention = dto,
                StationName = stationName
            };
        }

        [Authorize(SmartConcretePermissions.Mentions.Edit)]
        public async Task<GetMentionForEditOutput> GetMentionForEdit(Guid Id)
        {
            // Încarcă mențiunea împreună cu relația StationFk
            var query = await _mentionRepository.WithDetailsAsync(x => x.StationFk);

            var mention = await AsyncExecuter.FirstOrDefaultAsync(query.Where(x => x.Id == Id));
            if (mention == null)
            {
                throw new EntityNotFoundException(typeof(Mention));
            }

            // Maparea mențiunii
            var dto = ObjectMapper.Map<Mention, CreateOrEditMentionDto>(mention);

            // Obține numele stației direct din relația încărcată
            string stationName = mention.StationFk?.Name ?? "";

            return new GetMentionForEditOutput
            {
                Mention = dto,
                StationName = stationName
            };
        }

        public async Task<ResponseOrderId> CreateOrEdit(CreateOrEditMentionDto input)
        {
            if (input.Id == null || input.Id == Guid.Empty)
                return await Create(input);
            else
                return await Update(input);
        }

        [Authorize(SmartConcretePermissions.Mentions.Create)]
        protected async Task<ResponseOrderId> Create(CreateOrEditMentionDto input)
        {
            var result = new ResponseOrderId();

            var check = await CheckIfExist(input, false);
            if (!check.success)
            {
                result.success = false;
                result.error = check.error;
                return result;
            }

            var entity = ObjectMapper.Map<CreateOrEditMentionDto, Mention>(input);
            await _mentionRepository.InsertAsync(entity, autoSave: true);

            result.success = true;
            return result;
        }

        [Authorize(SmartConcretePermissions.Mentions.Edit)]
        protected async Task<ResponseOrderId> Update(CreateOrEditMentionDto input)
        {
            var result = new ResponseOrderId();

            var check = await CheckIfExist(input, true);
            if (!check.success)
            {
                result.success = false;
                result.error = check.error;
                return result;
            }

            var entity = await _mentionRepository.GetAsync(input.Id.Value);
            ObjectMapper.Map(input, entity);
            await _mentionRepository.UpdateAsync(entity, autoSave: true);

            result.success = true;
            return result;
        }

        public async Task<ResponseCheck> CheckIfExist(CreateOrEditMentionDto input, bool isEdit)
        {
            var existing = isEdit
                ? await _mentionRepository.FirstOrDefaultAsync(x => x.Date.Date == input.Date.Date && x.StationId == input.StationId && x.Text == input.Text)
                : await _mentionRepository.FirstOrDefaultAsync(x => x.Date.Date == input.Date.Date && x.StationId == input.StationId);

            if (existing == null)
                return new ResponseCheck { success = true };

            return new ResponseCheck
            {
                success = false,
                error = new Error
                {
                    Message = "Exista deja o mentiune pentru statia aleasa si ziua curenta"
                }
            };
        }

        [Authorize(SmartConcretePermissions.Mentions.Delete)]
        public async Task DeleteAsync(Guid Id)
        {
            await _mentionRepository.DeleteAsync(Id);
        }

    

        [Authorize(SmartConcretePermissions.Mentions.Default)]
        public async Task<List<MentionStationLookupTableDto>> GetAllStationForTableDropdown()
        {
            var stations = await _lookupStationRepository.GetQueryableAsync();
            var list = await AsyncExecuter.ToListAsync(stations);

            return list.Select(s => new MentionStationLookupTableDto
            {
                Id = s.Id,
                DisplayName = s.Name ?? ""
            }).ToList();
        }
    }

    public class ResponseCheck
    {
        public bool success { get; set; }
        public Error error { get; set; }
    }

   
}
