using System;

using System.ComponentModel.DataAnnotations;

namespace MOPS.SmartConcrete.ClientAttachs.Dtos
{
    public class GetClientAttachForEditOutput
    {
        public CreateOrEditClientAttachDto ClientAttach { get; set; }

        public string ClientListClientName { get; set; }

        public string FileFileName { get; set; }

    }
}