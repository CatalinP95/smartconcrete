
using System;
using Volo.Abp.Application.Dtos;

namespace MOPS.SmartConcrete.OrderXStations.Dtos
{
    public class GetAllOrderXStationsInput : PagedAndSortedResultRequestDto
    {
        public string Filter { get; set; }

        public string OrderOrderCodeFilter { get; set; }

        public string StationNameFilter { get; set; }

    }
}