using System;

using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using MOPS.SmartConcrete.ClientXCodes.Dtos;
using Volo.Abp.Application.Dtos;

namespace MOPS.SmartConcrete.ClientLists.Dtos
{
    public class CreateOrEditClientListDto 
    {
        public Guid? Id { get; set; }
        public string NumeClient { get; set; }

        public string LastName { get; set; }
        public string FirstName { get; set; }   

        public string E_Mail { get; set; }

        public string Telefon { get; set; }

        public string CodFiscal_CI { get; set; }

        public string NrInreg_CNP { get; set; }


        public string? ObsModifyByContract { get; set; }

        public Guid? PartnerId { get; set; }




        public bool scpTVA { get; set; }

        public List<ClientAttachs.Dtos.ClientAttachDto>? ClientAttachList { get; set; }
     
        public List<Addresses.Dtos.AddressDto>? Addresses { get; set; }



        public bool Editable { get; set; }

        public Guid? LastModifierId { get; set; }
        public DateTime? LastModificationTime { get; set; }
        public Guid? CreatorId { get; set; }

    }

    public class Response {
        public bool Success { get; set; }
        public Error Error { get; set; }
        public GetClientListForViewDto clientModify {get;set;}

    }

    public class Error
    {
        public string Code { get; set; }
        public string Message { get; set; }
        public string Details { get; set; }
    }   

}