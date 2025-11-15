using System;

namespace MOPS.SmartConcrete.Products.Dtos
{
    public class ProductLookupTableDto
    {
        public Guid Id { get; set; }

        public string Name { get; set; }

        public string Code { get; set; }

        public string Class { get; set; }

        public string Description { get; set; }
    }
}
