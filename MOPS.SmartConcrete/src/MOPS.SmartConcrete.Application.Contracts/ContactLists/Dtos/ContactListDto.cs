using System;

using Volo.Abp.Application.Dtos;
namespace MOPS.SmartConcrete.ContactLists.Dtos
{
    public class ContactListDto 
    {
        public Guid? Id { get; set; }
        public string FirstName { get; set; }

        public string LastName { get; set; }

        public string? Position { get; set; }

        public string Phone { get; set; }

        public string? Email { get; set; }

        public string? Coments { get; set; }

        public Guid? AddressId { get; set; }

    }
}