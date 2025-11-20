using System;
using Volo.Abp.Application.Dtos;

namespace MOPS.SmartConcrete.Mentions.Dtos
{
    public class MentionDto 
    {
        public Guid? Id { get; set; }
        public string Text { get; set; }

        public DateTime Date { get; set; }

        public Guid? StationId { get; set; }

    }
}

