using MOPS.SmartConcrete.Products.Dtos;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MOPS.SmartConcrete.ElementXProduct.Dtos
{
    public class ElementXProductDto
    {
        public Guid Id { get; set; }
        public Guid? ElementId { get; set; }
        public Guid? ProductId { get; set; }
        public ProductDto? Product { get; set; }
    }
}
