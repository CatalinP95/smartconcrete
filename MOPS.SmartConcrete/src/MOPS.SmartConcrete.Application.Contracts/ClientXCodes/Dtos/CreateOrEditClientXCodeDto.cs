using System;
using Volo.Abp.Application.Dtos;
using System.ComponentModel.DataAnnotations;

namespace MOPS.SmartConcrete.ClientXCodes.Dtos
{
    public class CreateOrEditClientXCodeDto 
    {
        public Guid? Id { get; set; }
        public Guid? AddressId { get; set; }

        public Guid? ProductId { get; set; }

    }
}