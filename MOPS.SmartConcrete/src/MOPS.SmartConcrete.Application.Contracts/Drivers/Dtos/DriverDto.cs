using System;
using Volo.Abp.Application.Dtos;

namespace MOPS.SmartConcrete.Drivers.Dtos
{
    public class DriverDto 
    {
        public Guid? Id { get; set; }
        public string FirstName { get; set; }

        public string LastName { get; set; }

        public string LicenseNumber { get; set; }

        public string PhoneNumber { get; set; }

        public string Email { get; set; }

        public DateTime HireDate { get; set; }

        public bool IsActive { get; set; }

        public Guid? PositionId { get; set; }

        public Guid? CarId { get; set; }

    }
}