using System;

using System.ComponentModel.DataAnnotations;
using Volo.Abp.Application.Dtos;
namespace MOPS.SmartConcrete.ClientTypes.Dtos
{
    public class CreateOrEditClientTypeDto 
    {
        public Guid? Id { get; set; }
        public string TipClient { get; set; }

    }
}