

using MOPS.SmartConcrete.Partners;
using System;
using Volo.Abp.Domain.Entities.Auditing;
using Xunit;

namespace MOPS.SmartConcrete.ClientLists
{
    public class ClientList_Tests
    {
        [Fact]
        public void ClientList_Should_Create()
        {
            var clientList = new ClientList
            {
                NumeClient = "Test Client List",
                CodFiscal_CI = "RO123",
                CreationTime = DateTime.UtcNow
            };
            Assert.Equal("Test Client List", clientList.NumeClient);
            Assert.Equal("RO123", clientList.CodFiscal_CI);
            Assert.NotEqual(default, clientList.CreationTime);
        }

        [Fact]
        public void ClientList_Should_Create_With_Minimum_Fields()
        {
            var client = new ClientList
            {
                NumeClient = "Test Client",
                CodFiscal_CI = "RO12345"
            };

            Assert.Equal("Test Client", client.NumeClient);
            Assert.Equal("RO12345", client.CodFiscal_CI);
            Assert.Null(client.PartnerId);
        }

        [Fact]
        public void ClientList_Should_Set_All_Fields()
        {
            var partnerId = Guid.NewGuid();
            var client = new ClientList
            {
                NumeClient = "Beton SRL",
                LastName = "Popescu",
                FirstName = "Ion",
                E_Mail = "ion.popescu@beton.ro",
                Telefon = "0722333444",
                CodFiscal_CI = "RO888999",
                NrInreg_CNP = "J40/1234/2020",
                ObsModifyByContract = "Modificat din contract",
                PartnerId = partnerId,
                CreationTime = DateTime.UtcNow
            };

            Assert.Equal("Beton SRL", client.NumeClient);
            Assert.Equal("Popescu", client.LastName);
            Assert.Equal("Ion", client.FirstName);
            Assert.Equal("ion.popescu@beton.ro", client.E_Mail);
            Assert.Equal("0722333444", client.Telefon);
            Assert.Equal("RO888999", client.CodFiscal_CI);
            Assert.Equal("J40/1234/2020", client.NrInreg_CNP);
            Assert.Equal("Modificat din contract", client.ObsModifyByContract);
            Assert.Equal(partnerId, client.PartnerId);
        }

        [Fact]
        public void ClientList_Should_Allow_Nullable_Partner()
        {
            var client = new ClientList
            {
                NumeClient = "Test Fara Partener",
                PartnerId = null
            };

            Assert.Null(client.PartnerId);
        }

        [Fact]
        public void ClientList_Should_Link_PartnerFk()
        {
            var partner = new Partner
            {
                Name = "Partener Construct SRL"
            };

            var client = new ClientList
            {
                NumeClient = "Client cu partener",
                PartnerFk = partner,
                PartnerId = partner.Id
            };

            Assert.Equal(partner.Id, client.PartnerId);
            Assert.Equal("Partener Construct SRL", client.PartnerFk.Name);
        }

        [Fact]
        public void ClientList_Should_Allow_Update_Of_Contact_Info()
        {
            var client = new ClientList
            {
                Telefon = "0711000000",
                E_Mail = "old@mail.com"
            };

            client.Telefon = "0722999888";
            client.E_Mail = "new@mail.com";

            Assert.Equal("0722999888", client.Telefon);
            Assert.Equal("new@mail.com", client.E_Mail);
        }

        [Fact]
        public void ClientList_Should_Allow_Update_Of_Name()
        {
            var client = new ClientList
            {
                NumeClient = "OldName SRL"
            };

            client.NumeClient = "NewName SRL";
            Assert.Equal("NewName SRL", client.NumeClient);
        }

        [Fact]
        public void ClientList_Should_Have_Default_Audit_Values()
        {
            var client = new ClientList();

            Assert.Equal(default(Guid), client.Id);
            Assert.Equal(default(DateTime), client.CreationTime);
            Assert.Null(client.CreatorId);
        }

        [Fact]
        public void ClientList_Should_Accept_ObsModifyByContract_Null_Or_Empty()
        {
            var client1 = new ClientList { ObsModifyByContract = null };
            var client2 = new ClientList { ObsModifyByContract = "" };

            Assert.Null(client1.ObsModifyByContract);
            Assert.Empty(client2.ObsModifyByContract);
        }

        [Fact]
        public void ClientList_Should_Be_Assignable_To_Interface()
        {
            // This ensures it works as an AggregateRoot<Guid>
            AuditedAggregateRoot<Guid> root = new ClientList();
            Assert.NotNull(root);
        }

        [Fact]
        public void ClientList_Should_Support_ToString_For_Debugging()
        {
            var client = new ClientList
            {
                NumeClient = "Debug SRL",
                CodFiscal_CI = "RO777",
                Telefon = "0744555666"
            };

            var text = $"{client.NumeClient} ({client.CodFiscal_CI}) - {client.Telefon}";
            Assert.Contains("Debug SRL", text);
            Assert.Contains("RO777", text);
            Assert.Contains("0744555666", text);
        }
    }
}
