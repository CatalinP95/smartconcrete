
using MOPS.SmartConcrete.OrderXStations.Dtos;
using System.Collections.Generic;

namespace MOPS.SmartConcrete.Orders.Dtos
{
    public class GetOrderForViewDto
    {
        public OrderDto Order { get; set; }

        public string ClientName { get; set; }

        public string AddressDisplayProperty { get; set; }

        public string Product { get; set; }

        public string ElementDisplyProperty { get; set; }

        public string Status { get; set; }

        public string StatusColor { get; set; }

        public List<GetOrderXStationForEditOutput> orderXStation { get; set; }

    }
}