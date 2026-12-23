using System;
using System.ComponentModel.DataAnnotations.Schema;
using MOPS.SmartConcrete.Products;
using Volo.Abp.Domain.Entities.Auditing;

namespace MOPS.SmartConcrete.Supply;

// stocul unui material din rețete și furnizorul lui
public class MaterialStock : AuditedAggregateRoot<Guid>
{
    public virtual Guid ProductId { get; set; }

    [ForeignKey("ProductId")]
    public Product? ProductFk { get; set; }

    public virtual string Code { get; set; } = string.Empty;
    public virtual string Name { get; set; } = string.Empty;
    public virtual string Unit { get; set; } = string.Empty;

    public virtual decimal Quantity { get; set; }
    // Sub acest nivel se comandă.
    public virtual decimal ReorderPoint { get; set; }
    // Lotul minim al furnizorului; comenzile se rotunjesc la multipli.
    public virtual decimal MinOrderQty { get; set; }
    // Peste această cantitate comanda nu pleacă fără dispecer.
    public virtual decimal AutoOrderMaxQty { get; set; }
    public virtual int LeadTimeDays { get; set; } = 2;

    public virtual string? SupplierName { get; set; }
    public virtual string? SupplierEmail { get; set; }

    public virtual DateTime? LastDeliveryAt { get; set; }

    public void Receive(decimal quantity, DateTime now)
    {
        Quantity += quantity;
        LastDeliveryAt = now;
    }
}
