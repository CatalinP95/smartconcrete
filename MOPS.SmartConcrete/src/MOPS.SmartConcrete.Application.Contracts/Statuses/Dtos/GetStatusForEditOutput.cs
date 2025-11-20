using System;

using System.ComponentModel.DataAnnotations;

namespace MOPS.SmartConcrete.Statuses.Dtos
{
    public class GetStatusForEditOutput
    {
        public CreateOrEditStatusDto Status { get; set; }

        public string StatusTypeName { get; set; }

    }
}