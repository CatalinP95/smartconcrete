using System;


namespace MOPS.SmartConcrete.OrderXStations.Dtos
{
    public class OrderXStationDto 
    {
        public Guid Id { get; set; }
        public decimal Qtty { get; set; }

        public Guid? OrderId { get; set; }

        public Guid? StationId { get; set; }

    }
}