using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;

using System;

using MOPS.SmartConcrete.Products.Dtos;
using Volo.Abp.Application.Services;
using System.Collections.Generic;

namespace MOPS.SmartConcrete.Products
{
    public interface IProductsAppService : IApplicationService
    {
        Task<PagedResultDto<GetProductForViewDto>> GetAll();

        Task<GetProductForViewDto> GetProductForView(Guid Id);

        Task<GetProductForEditOutput> GetProductForEdit(Guid Id);


        Task CreateOrEdit(CreateOrEditProductDto input);

        Task DeleteAsync(Guid Id);


        Task<List<ProductLookupTableDto>> GetAllProductsForTableDropdown();

    }
}