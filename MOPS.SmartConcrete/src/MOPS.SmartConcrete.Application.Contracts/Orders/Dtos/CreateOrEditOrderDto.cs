using System;

using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using MOPS.SmartConcrete.Deliveries.Dtos;
using MOPS.SmartConcrete.OrderXStations.Dtos;


namespace MOPS.SmartConcrete.Orders.Dtos
{
    public class CreateOrEditOrderDto 
    {
        public Guid? Id { get; set; }
        public virtual DateTime Date { get; set; }

        public virtual string? Time { get; set; }

        public string? OrderCode { get; set; }

        public decimal RequestVolume { get; set; }

        public decimal DeliveredVolume { get; set; }

        public string? Pump { get; set; }

        public virtual Guid? ElementId { get; set; }

        public string? Phone { get; set; }

        public string? ContactPerson { get; set; }

        public string? Restrictions { get; set; }

        public Guid? ClientId { get; set; }

        public Guid? AddressId { get; set; }

        public Guid? ProductId { get; set; }

        public bool? isReadOnly { get; set; }
        public Guid? StatusId { get; set; }

        public string? Obs { get; set; }

        public bool? IsExported { get; set; }

        public List<GetDeliveryForEditOutput>? createOrEditDeliveryDtos { get; set; }

        public List<GetOrderXStationForEditOutput>? OrderXStation { get; set; }

    }
}