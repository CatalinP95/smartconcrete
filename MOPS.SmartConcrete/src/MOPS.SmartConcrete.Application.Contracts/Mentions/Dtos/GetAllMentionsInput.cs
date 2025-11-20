
using System;

namespace MOPS.SmartConcrete.Mentions.Dtos
{
    public class GetAllMentionsInput 
    {
        public string Filter { get; set; }

        public string TextFilter { get; set; }

        public DateTime? MaxDateFilter { get; set; }
        public DateTime? MinDateFilter { get; set; }

        public string StationNameFilter { get; set; }

    }
}

