
using System;
using Volo.Abp.Domain.Entities.Auditing;
namespace MOPS.SmartConcrete.Departments;


    public class Department : AuditedAggregateRoot<Guid>
    {

        public virtual string DepartamentName { get; set; }

    }
