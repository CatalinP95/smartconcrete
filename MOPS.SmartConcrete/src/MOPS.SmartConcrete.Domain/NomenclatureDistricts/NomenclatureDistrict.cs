using System;
using System.ComponentModel.DataAnnotations.Schema;
using Volo.Abp.Domain.Entities.Auditing;
namespace MOPS.SmartConcrete.NomenclatureDistricts;


public class NomenclatureDistrict : AuditedAggregateRoot<Guid>
{

    public int cod { get; set; }

    public virtual string denumire { get; set; }

    public virtual string auto { get; set; }

    public virtual int ordine { get; set; }

}
