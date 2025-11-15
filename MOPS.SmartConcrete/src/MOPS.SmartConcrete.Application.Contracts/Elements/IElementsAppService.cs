using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;

using MOPS.SmartConcrete.Elements.Dtos;
using Volo.Abp.Application.Services;

using System.Collections.Generic;

namespace MOPS.SmartConcrete.Elements
{

    public interface IElementsAppService : IApplicationService
    {
        Task<PagedResultDto<GetElementForViewDto>> GetAll();

        Task<GetElementForEditOutput> GetElementForEdit(Guid Id);

        Task CreateOrEdit(CreateOrEditElementDto input);

        Task DeleteAsync(Guid Id);

    }
}