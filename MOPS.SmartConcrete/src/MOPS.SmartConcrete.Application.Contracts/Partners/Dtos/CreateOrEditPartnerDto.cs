using System;
using Volo.Abp.Application.Dtos;
using System.ComponentModel.DataAnnotations;

namespace MOPS.SmartConcrete.Partners.Dtos
{
    public class CreateOrEditPartnerDto 
    {
        public Guid? Id { get; set; }
        public string Name { get; set; }

    }
}