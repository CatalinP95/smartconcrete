using System;

using System.ComponentModel.DataAnnotations;

namespace MOPS.SmartConcrete.Drivers.Dtos
{
    public class GetDriverForEditOutput
    {
        public CreateOrEditDriverDto Driver { get; set; }

        public string PositionName { get; set; }

        public string CarLicensePlate { get; set; }

    }
}