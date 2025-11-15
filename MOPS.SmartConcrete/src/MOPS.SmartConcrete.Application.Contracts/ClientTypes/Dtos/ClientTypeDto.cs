using System;

using Volo.Abp.Application.Dtos;
namespace MOPS.SmartConcrete.ClientTypes.Dtos
{
    public class ClientTypeDto
    {
        public Guid? Id { get; set; }
        public string TipClient { get; set; }

    }
}