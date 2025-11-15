
using System;

namespace MOPS.SmartConcrete.Elements.Dtos
{

    public class GetAllElementsInput 
    {
        public string Filter { get; set; }

        public string NameFilter { get; set; }

        public int? IsActiveFilter { get; set; }

    }
}