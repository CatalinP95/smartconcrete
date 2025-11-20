
using System;

namespace MOPS.SmartConcrete.ItemTypes.Dtos
{
    public class GetAllItemTypesInput 
    {
        public string Filter { get; set; }

        public string CodeFilter { get; set; }

        public string NameFilter { get; set; }

    }
}