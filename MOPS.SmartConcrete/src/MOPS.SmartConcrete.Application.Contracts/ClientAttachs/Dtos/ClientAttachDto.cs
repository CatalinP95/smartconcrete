using System;
using Volo.Abp.Application.Dtos;


namespace MOPS.SmartConcrete.ClientAttachs.Dtos
{
    public class ClientAttachDto 
    {
        public Guid? Id { get; set; }
        public string File { get; set; }

        public string Name { get; set; }

        public Guid? ClientListId { get; set; }

    }
}