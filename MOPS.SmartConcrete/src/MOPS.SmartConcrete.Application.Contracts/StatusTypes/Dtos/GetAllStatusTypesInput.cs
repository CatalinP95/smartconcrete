
using System;

namespace MOPS.SmartConcrete.StatusTypes.Dtos
{
    public class GetAllStatusTypesInput 
    {
        public string Filter { get; set; }

        public string NameFilter { get; set; }

        public string CodeFilter { get; set; }

    }
}