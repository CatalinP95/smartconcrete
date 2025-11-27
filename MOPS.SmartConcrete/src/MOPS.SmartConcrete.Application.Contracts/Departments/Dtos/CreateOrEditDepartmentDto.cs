using System;
using Volo.Abp.Application.Dtos;
using System.ComponentModel.DataAnnotations;

namespace MOPS.SmartConcrete.Departments.Dtos
{
    public class CreateOrEditDepartmentDto 
    {
        public Guid? Id { get; set; }
        public string DepartamentName { get; set; }

    }
}