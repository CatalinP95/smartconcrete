using System;

using System.ComponentModel.DataAnnotations;

namespace MOPS.SmartConcrete.Addresses.Dtos
{
    public class GetAddressForEditOutput
    {
        public CreateOrEditAddressDto Address { get; set; }

        public string ClientListDisplayProperty { get; set; }

    }
}