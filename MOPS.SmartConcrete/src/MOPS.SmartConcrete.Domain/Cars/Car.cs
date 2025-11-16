

using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace MOPS.SmartConcrete.Cars;

public class Car : AuditedAggregateRoot<Guid>
{

        public virtual string LicensePlate { get; set; }

        public virtual string Model { get; set; }

        public virtual int Year { get; set; }

        public virtual string VIN { get; set; }

        public virtual bool IsActive { get; set; }

        public virtual long Km { get; set; }

        public virtual DateTime Insurance { get; set; }

        public virtual DateTime Itp { get; set; }

        public virtual DateTime Vignette { get; set; }

    }