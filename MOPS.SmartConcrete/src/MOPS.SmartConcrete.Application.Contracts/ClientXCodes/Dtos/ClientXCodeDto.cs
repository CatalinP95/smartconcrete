using System;

using Volo.Abp.Application.Dtos;
namespace MOPS.SmartConcrete.ClientXCodes.Dtos
{
    public class ClientXCodeDto 
    {
        public Guid? Id { get; set; }
        public Guid? AddressId { get; set; }

        public Guid? ProductId { get; set; }

    }
}