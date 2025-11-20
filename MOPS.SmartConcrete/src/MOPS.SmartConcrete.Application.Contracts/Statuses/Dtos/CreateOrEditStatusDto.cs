using System;

using System.ComponentModel.DataAnnotations;
using Volo.Abp.Application.Dtos;

namespace MOPS.SmartConcrete.Statuses.Dtos
{
    public class CreateOrEditStatusDto 
    {
        public Guid? Id { get; set; }
        public string Name { get; set; }

        public string Color { get; set; }

       
        public string Code { get; set; }

        public Guid? StatusTypeId { get; set; }

    }
}