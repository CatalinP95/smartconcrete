
using System;

namespace MOPS.SmartConcrete.Stations.Dtos
{
    public class GetAllStationsForExcelInput
    {
        public string Filter { get; set; }

        public string NameFilter { get; set; }

        public string AddressFilter { get; set; }

        public string CodeFilter { get; set; }

    }
}