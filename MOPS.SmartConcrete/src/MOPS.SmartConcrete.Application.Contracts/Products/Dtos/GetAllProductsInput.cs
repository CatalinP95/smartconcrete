
using System;

namespace MOPS.SmartConcrete.Products.Dtos
{
    public class GetAllProductsInput 
    {
        public string Filter { get; set; }

        public string NameFilter { get; set; }

        public string CodeFilter { get; set; }

        public string DescriptionFilter { get; set; }

        public string ClassFilter { get; set; }

        public int? IsActiveFilter { get; set; }

        public string ItemTypeNameFilter { get; set; }

        public string MeasuringUnitNameFilter { get; set; }

    }
}