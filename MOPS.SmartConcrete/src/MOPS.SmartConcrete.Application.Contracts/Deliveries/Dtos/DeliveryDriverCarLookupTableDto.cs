
using System;

namespace MOPS.SmartConcrete.Deliveries.Dtos
{
    public class DeliveryDriverCarLookupTableDto
    {
        public Guid key { get; set; }   
        public string Driver { get; set; }
        public string Car { get; set; }
    }
}