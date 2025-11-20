using System;
using Volo.Abp.Application.Dtos;
using System.ComponentModel.DataAnnotations;

namespace MOPS.SmartConcrete.Mentions.Dtos
{
    public class CreateOrEditMentionDto 
    {
        public Guid? Id { get; set; }
        public string Text { get; set; }

        public DateTime Date { get; set; }

        public Guid? StationId { get; set; }

    }
}