using System;

using System.ComponentModel.DataAnnotations;

namespace MOPS.SmartConcrete.ClientXCodes.Dtos
{
    public class GetClientXCodeForEditOutput
    {
        public CreateOrEditClientXCodeDto ClientXCode { get; set; }

        public string Address { get; set; }

        public string ProductDisplayProperty { get; set; }

    }
}