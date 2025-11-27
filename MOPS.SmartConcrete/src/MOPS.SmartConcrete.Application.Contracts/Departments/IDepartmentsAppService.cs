using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;

using MOPS.SmartConcrete.Departments.Dtos;
using Volo.Abp.Application.Services;


namespace MOPS.SmartConcrete.Departments
{
    public interface IDepartmentsAppService : IApplicationService
    {
        Task<PagedResultDto<GetDepartmentForViewDto>> GetAll();

        Task<GetDepartmentForEditOutput> GetDepartmentForEdit(Guid Id);

        Task CreateOrEdit(CreateOrEditDepartmentDto input);

        Task DeleteAsync(Guid Id);

    }
}