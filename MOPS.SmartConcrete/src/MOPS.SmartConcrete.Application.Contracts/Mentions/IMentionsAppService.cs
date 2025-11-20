using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;

using MOPS.SmartConcrete.Mentions.Dtos;
using Volo.Abp.Application.Services;
using System.Collections.Generic;


namespace MOPS.SmartConcrete.Mentions
{

    public interface IMentionsAppService : IApplicationService
    {
        Task<PagedResultDto<GetMentionForViewDto>> GetAll();

        Task<GetMentionForViewDto> GetMentionForView(Guid Id);

        Task<GetMentionForEditOutput> GetMentionForEdit(Guid Id);

        //Task<ResponseOrderId> CreateOrEdit(CreateOrEditMentionDto input);

        Task DeleteAsync(Guid Id);

        Task<List<MentionStationLookupTableDto>> GetAllStationForTableDropdown();

    }
}