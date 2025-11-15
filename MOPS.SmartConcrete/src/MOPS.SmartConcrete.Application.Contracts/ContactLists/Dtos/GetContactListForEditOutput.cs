using System;

using System.ComponentModel.DataAnnotations;

namespace MOPS.SmartConcrete.ContactLists.Dtos
{
    public class GetContactListForEditOutput
    {
        public CreateOrEditContactListDto ContactList { get; set; }

        public string ClientListDisplayProperty { get; set; }

    }
}