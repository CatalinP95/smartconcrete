using MOPS.SmartConcrete.Deliveries.Dtos;
using System;
using System.Collections.Generic;

namespace MOPS.SmartConcrete.Orders.Dtos
{
    public class OrderDto 
    {
        public Guid Id { get; set; }
        public virtual DateTime Date { get; set; }

        public virtual string Time { get; set; }

        public string OrderCode { get; set; }

        public decimal RequestVolume { get; set; }

        public decimal DeliveredVolume { get; set; }

        public string Pump { get; set; }

        public virtual int? ElementId { get; set; }

        public string Phone { get; set; }

        public string ContactPerson { get; set; }

        public string Restrictions { get; set; }

        public Guid? ClientId { get; set; }

        public Guid? AddressId { get; set; }

        public Guid? ProductId { get; set; }


        public Guid? StatusId { get; set; }

        public string Obs { get; set; }

        public bool? IsExported { get; set; }

        public List<DeliveryDto> deliveryDtos  {get;set;}
    }
}