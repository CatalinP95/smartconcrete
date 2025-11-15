using System;

using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using MOPS.SmartConcrete.ClientAttachs.Dtos;
using MOPS.SmartConcrete.NomenclatureCities.Dtos;
using MOPS.SmartConcrete.ClientXCodes.Dtos;

namespace MOPS.SmartConcrete.ClientLists.Dtos
{
    public class GetClientListForEditOutput
    {
        public CreateOrEditClientListDto ClientList { get; set; }

        public string PartnerName { get; set; }


        public List<ClientAttachDto> ClientAttachList { get; set; }
        public List<NomenclatureCityDto> AssignedCities { get; set; }
    }        
}