using MOPS.SmartConcrete.ClientLists.Dtos;
using MOPS.SmartConcrete.OrderXStations.Dtos;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace MOPS.SmartConcrete.Orders.Dtos
{
    public class GetOrderForEditOutput
    {
        public CreateOrEditOrderDto Order { get; set; }

        public string ClientName { get; set; }

        public string AddressDisplayProperty { get; set; }

        public string Product { get; set; }


        public string ElementDisplayProperty { get; set; }
        public string Status { get; set; }

        public string StatusColor { get; set; }

        public string StatusCode { get; set; }

        public bool IsPlan { get; set;}
        public bool IsInExec { get; set; }
        public bool IsInEdit { get; set; }
        public bool IsReadOnly { get; set; }
        public List<GetOrderXStationForEditOutput> OrderXStations { get; set; }
    }

    public class ResponseOrderId
    {
        public bool success { get; set; }
        public Error error { get; set; }

        public Guid OrderId { get; set; }
    }

}