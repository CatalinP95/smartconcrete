using MOPS.SmartConcrete.Address;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.Domain.Entities.Auditing;

namespace MOPS.SmartConcrete.ElementXProduct
{
    public class ElementXProduct : AuditedAggregateRoot<Guid>
    
    {
        public virtual Guid? ElementId { get; set; }

        [ForeignKey("ElementId")]
        public Elements.Element ElementFk { get; set; }
        public virtual Guid? ProductId { get; set; }

        [ForeignKey("ProductId")]
        public Products.Product ProductFk { get; set; }
    }
}

