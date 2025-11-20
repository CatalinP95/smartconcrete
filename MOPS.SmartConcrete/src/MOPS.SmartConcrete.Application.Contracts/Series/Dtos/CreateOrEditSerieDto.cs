using System;
using Volo.Abp.Application.Dtos;
using System.ComponentModel.DataAnnotations;

namespace MOPS.SmartConcrete.Series.Dtos
{
    public class CreateOrEditSerieDto 
    {
        public Guid? Id { get; set; }
        public string Code { get; set; }

        public DateTime From { get; set; }

        public DateTime To { get; set; }

        public Guid? StationId { get; set; }

    }
}