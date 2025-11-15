using System;

using System.ComponentModel.DataAnnotations;
using MOPS.SmartConcrete.ClientXCodes.Dtos;
using System.Collections.Generic;
using Volo.Abp.Application.Dtos;

namespace MOPS.SmartConcrete.Addresses.Dtos
{
    public class CreateOrEditAddressDto 
    {
        public Guid? Id { get; set; }
        public string Country { get; set; }

        public string District { get; set; }

        public string City { get; set; }

        public Guid DistrictCode { get; set; }

        public Guid CityCode { get; set; }

        public string Street { get; set; }

        public string No { get; set; }

        public string AdditionalInfo { get; set; }

        public Guid? ClientListId { get; set; }

        public List<ContactLists.Dtos.ContactListDto> ContactLists { get; set; }

        public List<ClientXCodeDto> ClientXCodes { get; set; }

    }
}