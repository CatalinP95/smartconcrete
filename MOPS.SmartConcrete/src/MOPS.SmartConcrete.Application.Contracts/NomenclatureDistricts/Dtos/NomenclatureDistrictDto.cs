using System;


namespace MOPS.SmartConcrete.NomenclatureDistricts.Dtos
{
    public class NomenclatureDistrictDto 
    { 
        public Guid? Id { get; set; }
        public int cod { get; set; }

        public string denumire { get; set; }

        public string auto { get; set; }

        public int ordine { get; set; }

    }
}