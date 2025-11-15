
using System;

namespace MOPS.SmartConcrete.ClientLists.Dtos
{
    public class GetAllClientListsInput 
    {
        public string Filter { get; set; }

        public int? MaxReverificatFilter { get; set; }
        public int? MinReverificatFilter { get; set; }

        public string PartnerNameFilter { get; set; }



        public Guid? CustomerStatusId { get; set; }

        public string DateFilter { get; set; }

    }
}