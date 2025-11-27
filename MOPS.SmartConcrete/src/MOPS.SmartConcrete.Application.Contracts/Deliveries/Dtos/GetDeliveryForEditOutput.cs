using System;

using System.ComponentModel.DataAnnotations;

namespace MOPS.SmartConcrete.Deliveries.Dtos
{
    public class GetDeliveryForEditOutput
    {
        public CreateOrEditDeliveryDto? Delivery { get; set; }

        public string? ClientDisplayProperty { get; set; }

        public string? Product { get; set; }

        public string? StatusDisplayProperty { get; set; }

        public string? StatusCodeDisplayProperty { get; set; }

        public bool IsReadOnly { get; set; }

        public string? OrderOrderCode { get; set; }

        public string? OrderStation { get; set; }

        public string? StationName { get; set; }

    }
}