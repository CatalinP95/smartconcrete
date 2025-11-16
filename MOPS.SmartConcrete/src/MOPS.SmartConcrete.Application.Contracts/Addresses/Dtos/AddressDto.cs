using System;
using System.Collections.Generic;

using MOPS.SmartConcrete.ClientXCodes.Dtos;
using Volo.Abp.Application.Dtos;

namespace MOPS.SmartConcrete.Addresses.Dtos
{
    public class AddressDto 
    {
        public Guid? Id { get; set; }
        public string Country { get; set; }

        public Guid? DistrictCodeId { get; set; }

        public Guid? CityCodeId { get; set; }

        public string Street { get; set; }

        public string No { get; set; }

        public string? AdditionalInfo { get; set; }

        public Guid? ClientListId { get; set; }

        public List<ContactLists.Dtos.ContactListDto> ContactLists { get; set; }

        public List<ClientXCodeDto> ClientXCodes { get; set; }

    }
}