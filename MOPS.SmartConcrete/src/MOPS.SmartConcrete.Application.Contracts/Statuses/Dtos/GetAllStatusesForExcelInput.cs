
using System;

namespace MOPS.SmartConcrete.Statuses.Dtos
{
    public class GetAllStatusesForExcelInput
    {
        public string Filter { get; set; }

        public string NameFilter { get; set; }

        public string ColorFilter { get; set; }

        public string CodeFilter { get; set; }

        public string StatusTypeNameFilter { get; set; }

    }
}