
using System;

namespace MOPS.SmartConcrete.Addresses.Dtos
{
    public class GetAllAddressesInput 
    {
        public string Filter { get; set; }

        public string NoFilter { get; set; }

        public string ClientListDisplayPropertyFilter { get; set; }

    }
}