using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MOPS.SmartConcrete.ElementXProduct.Dtos
{
    public class CreateOrEditElementXProductDto
    {
        public Guid? Id { get; set; }
        public Guid? ElementId { get; set; }
        public Guid? ProductId { get; set; }
    }
}
