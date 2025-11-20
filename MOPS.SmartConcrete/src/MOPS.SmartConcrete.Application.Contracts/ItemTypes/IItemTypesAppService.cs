using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;

using MOPS.SmartConcrete.ItemTypes.Dtos;
using Volo.Abp.Application.Services;

using System.Collections.Generic;

namespace MOPS.SmartConcrete.ItemTypes
{
    public interface IItemTypesAppService : IApplicationService
    {
        Task<PagedResultDto<GetItemTypeForViewDto>> GetAll();

        Task<GetItemTypeForViewDto> GetItemTypeForView(Guid Id);

        Task<GetItemTypeForEditOutput> GetItemTypeForEdit(Guid Id);


        Task CreateOrEdit(CreateOrEditItemTypeDto input);

        Task DeleteAsync(Guid Id);


    }
}