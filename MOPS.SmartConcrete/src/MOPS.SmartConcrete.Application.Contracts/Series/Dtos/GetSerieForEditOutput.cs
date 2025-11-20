using System;

using System.ComponentModel.DataAnnotations;

namespace MOPS.SmartConcrete.Series.Dtos
{
    public class GetSerieForEditOutput
    {
        public CreateOrEditSerieDto Serie { get; set; }

        public string StationName { get; set; }

    }
}