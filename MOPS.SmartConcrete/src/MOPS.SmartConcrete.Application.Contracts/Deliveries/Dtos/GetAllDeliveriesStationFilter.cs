using System.Collections.Generic;
using System;

namespace MOPS.SmartConcrete.Deliveries.Dtos
{
    public class GetAllDeliveriesStationFilter
    {

        public List<Guid>? SelectedStations { get; set; }

        public DateTime? DateFilter { get; set; }   

    }
}