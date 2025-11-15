using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace MOPS.SmartConcrete.NomenclatureCities;

public class NomenclatureCity : AuditedAggregateRoot<Guid>
{
    public virtual int jud_cod { get; set; }
    public virtual int cod { get; set; }

    public virtual int? Cod_POLITIE { get; set; }

    public virtual string denumire { get; set; }

    public virtual string tpl_cod { get; set; }

    public virtual int? cod_postal { get; set; }

    public virtual string sar_cod { get; set; }

    public virtual int? loc_jud_cod { get; set; }

    public virtual int? loc_cod { get; set; }

    public virtual string are_primarie { get; set; }

    public virtual int? cod_fiscal_primarie { get; set; }

    public virtual int? cod_politie_tata { get; set; }

    public virtual string sar_cod_mf { get; set; }

    public virtual int? cod_siruta { get; set; }

    public virtual int? cod_siruta_tata { get; set; }
}