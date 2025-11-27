using System;

using System.ComponentModel.DataAnnotations;

namespace MOPS.SmartConcrete.OrderXStations.Dtos
{
    public class CreateOrEditOrderXStationDto 
    {
        public Guid? Id { get; set; }
        public decimal? DeliveredQtty { get; set; }
        public decimal Qtty { get; set; }

        public Guid? OrderId { get; set; }

        public Guid? StationId { get; set; }

    }
}