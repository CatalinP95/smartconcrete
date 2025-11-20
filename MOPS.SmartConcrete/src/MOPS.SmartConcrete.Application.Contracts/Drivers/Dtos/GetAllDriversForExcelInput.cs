
using System;

namespace MOPS.SmartConcrete.Drivers.Dtos
{
    public class GetAllDriversForExcelInput
    {
        public string Filter { get; set; }

        public string FirstNameFilter { get; set; }

        public string LastNameFilter { get; set; }

        public string LicenseNumberFilter { get; set; }

        public string PhoneNumberFilter { get; set; }

        public string EmailFilter { get; set; }

        public DateTime? MaxHireDateFilter { get; set; }
        public DateTime? MinHireDateFilter { get; set; }

        public int? IsActiveFilter { get; set; }

        public string PositionNameFilter { get; set; }

        public string CarLicensePlateFilter { get; set; }

    }
}