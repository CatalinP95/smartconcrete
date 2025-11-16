

using System;
using System.ComponentModel.DataAnnotations.Schema;
using Volo.Abp.Domain.Entities.Auditing;

namespace MOPS.SmartConcrete.Address;

public class Address : AuditedAggregateRoot<Guid>
{

        public virtual string Country { get; set; }

        public virtual Guid? DistrictCodeId { get; set; }
        [ForeignKey("DistrictCodeId")]
        public NomenclatureDistricts.NomenclatureDistrict NomenclatureDistrictFk { get; set; }

        public virtual Guid? CityCodeId { get; set; }
        [ForeignKey("CityCodeId")]
        public NomenclatureCities.NomenclatureCity NomenclatureCityFk { get; set; }
        public virtual string Street { get; set; }

        public virtual string No { get; set; }

        public virtual string? AdditionalInfo { get; set; }

        public virtual Guid? ClientListId { get; set; }

        [ForeignKey("ClientListId")]
        public ClientLists.ClientList ClientListFk { get; set; }

    }
