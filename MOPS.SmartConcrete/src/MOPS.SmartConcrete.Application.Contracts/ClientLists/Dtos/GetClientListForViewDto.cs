using System;

namespace MOPS.SmartConcrete.ClientLists.Dtos
{
    public class GetClientListForViewDto
    {
        public ClientListDto ClientList { get; set; }

        public string PartnerName { get; set; }

        public string CreateUser { get; set; }
        public DateTime CreationTime { get; set; }

        public string ModifyUser { get; set; }
        public DateTime? ModifyTime { get; set; }

    }
}