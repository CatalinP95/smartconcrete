using System.Collections.Generic;

namespace MOPS.SmartConcrete.Deliveries.Dtos
{
    public class GetDeliveryForViewDto
    {
        public DeliveryDto Delivery { get; set; }

        public string ClientDisplayProperty { get; set; }

        public string Product { get; set; }

        public string AddressDisplayProperty { get; set; }

        public string CementClassCementClass { get; set; }

        public string StatusDisplayProperty { get; set; }

        public string StatusColor { get; set; }

        public string OrderOrderCode { get; set; }

        public string OrderStation {  get; set; }
    }
}