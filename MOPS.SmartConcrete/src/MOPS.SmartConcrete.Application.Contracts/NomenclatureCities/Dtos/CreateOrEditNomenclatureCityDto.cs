using System;
using Volo.Abp.Application.Dtos;
using System.ComponentModel.DataAnnotations;

namespace MOPS.SmartConcrete.NomenclatureCities.Dtos
{
    public class CreateOrEditNomenclatureCityDto 
    {
        public Guid? Id { get; set; }
        public int cod { get; set; }

        public int Cod_POLITIE { get; set; }

        public string denumire { get; set; }

        public string tpl_cod { get; set; }

        public int cod_postal { get; set; }

        public string sar_cod { get; set; }

        public int loc_jud_cod { get; set; }

        public int loc_cod { get; set; }

        public string are_primarie { get; set; }

        public int cod_fiscal_primarie { get; set; }

        public int cod_politie_tata { get; set; }

        public string sar_cod_mf { get; set; }

        public int cod_siruta { get; set; }

        public int cod_siruta_tata { get; set; }

        public int jud_cod { get; set; }

    }
}