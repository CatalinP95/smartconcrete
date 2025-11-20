using System;

using System.ComponentModel.DataAnnotations;

namespace MOPS.SmartConcrete.Mentions.Dtos
{
    public class GetMentionForEditOutput
    {
        public CreateOrEditMentionDto Mention { get; set; }

        public string StationName { get; set; }

    }
}

