using System;
using System.Collections.Generic;

using Volo.Abp.Application.Dtos;
namespace MOPS.SmartConcrete.ClientLists.Dtos
{
    public class ClientListDto 
    {
        public Guid? Id { get; set; }
        public string NumeClient { get; set; }

        public string LastName { get;set; }
        public string FirstName { get; set; }   

        public string E_Mail { get; set; }

        public string Telefon { get; set; }

        public string CodFiscal_CI { get; set; }

        public string NrInreg_CNP { get; set; }

        public string CodCharisma { get; set; }

        public string? ObsModifyByContract { get; set; }


        public bool? scpTVA { get; set; }
        public int DestinatieClientId { get; set; }

        public int Reverificat { get; set; }

        public Guid? PartnerId { get; set; }


    }
}