using System;

using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using System.Dynamic;
using MOPS.SmartConcrete.ClientLists.Dtos;

namespace MOPS.SmartConcrete.OrderXStations.Dtos
{
    public class GetOrderXStationForEditOutput
    {
        public CreateOrEditOrderXStationDto? OrderXStation { get; set; }

        public string? OrderOrderCode { get; set; }

        public string? StationName { get; set; }

    }


    public class ResponseOrder
    {
        public bool success { get; set; }
        public Error? error { get; set; }
        public List<ExpandoObject>? orders { get; set; }
    }
}