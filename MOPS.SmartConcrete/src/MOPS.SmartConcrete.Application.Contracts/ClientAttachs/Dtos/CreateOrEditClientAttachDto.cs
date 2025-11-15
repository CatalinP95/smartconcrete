using System;
using Volo.Abp.Application.Dtos;
using System.ComponentModel.DataAnnotations;

namespace MOPS.SmartConcrete.ClientAttachs.Dtos
{
    public class CreateOrEditClientAttachDto 
    {
        public Guid? Id { get; set; }
        public byte[] File { get; set; }

        public string FileToken { get; set; }

        public string Name { get; set; }

        public Guid? ClientListId { get; set; }

    }
}