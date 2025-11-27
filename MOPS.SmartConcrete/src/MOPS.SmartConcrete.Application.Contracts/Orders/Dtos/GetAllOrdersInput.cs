
using System;
using System.Collections.Generic;

namespace MOPS.SmartConcrete.Orders.Dtos
{
    public class GetAllOrdersInput 
    {
        public Guid? clientIdFitter { get; set; }

        public DateTime? DateFilter { get; set; }
        
        public List<string>? SelectedStatuses { get; set; }

    }
}