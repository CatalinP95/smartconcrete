using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using MOPS.SmartConcrete.Departments.Dtos;
using MOPS.SmartConcrete.Permissions;

namespace MOPS.SmartConcrete.Departments
{
    [Authorize(SmartConcretePermissions.Departments.Default)]
    public class DepartmentsAppService : ApplicationService, IDepartmentsAppService
    {
        private readonly IRepository<Department, Guid> _departmentRepository;

        public DepartmentsAppService(IRepository<Department, Guid> departmentRepository)
        {
            _departmentRepository = departmentRepository;
        }

        public async Task<PagedResultDto<GetDepartmentForViewDto>> GetAll()
        {
            var query = await _departmentRepository.GetQueryableAsync();



            var totalCount = await AsyncExecuter.CountAsync(query);

            var list = await AsyncExecuter.ToListAsync(
                query
            );

            var dtos = list.Select(x => new GetDepartmentForViewDto
            {
                Department = ObjectMapper.Map<Department,DepartmentDto>(x)
            }).ToList();

            return new PagedResultDto<GetDepartmentForViewDto>(totalCount, dtos);
        }

        [Authorize(SmartConcretePermissions.Departments.Edit)]
        public async Task<GetDepartmentForEditOutput> GetDepartmentForEdit(Guid Id)
        {
            var entity = await _departmentRepository.GetAsync(Id);
            return new GetDepartmentForEditOutput
            {
                Department = ObjectMapper.Map<Department,CreateOrEditDepartmentDto>(entity)
            };
        }

        [Authorize(SmartConcretePermissions.Departments.Create)]
        protected async Task Create(CreateOrEditDepartmentDto input)
        {
            var entity = ObjectMapper.Map<CreateOrEditDepartmentDto,Department>(input);

            await _departmentRepository.InsertAsync(entity, autoSave: true);
        }

        [Authorize(SmartConcretePermissions.Departments.Edit)]
        protected async Task Update(CreateOrEditDepartmentDto input)
        {
            var entity = await _departmentRepository.GetAsync(input.Id.Value);
            ObjectMapper.Map(input, entity);
            await _departmentRepository.UpdateAsync(entity, autoSave: true);
        }

        public async Task CreateOrEdit(CreateOrEditDepartmentDto input)
        {
            if (input.Id == null || input.Id == Guid.Empty)
                await Create(input);
            else
                await Update(input);
        }

        [Authorize(SmartConcretePermissions.Departments.Delete)]
        public async Task DeleteAsync(Guid Id)
        {
            await _departmentRepository.DeleteAsync(Id);
        }
    }
}
