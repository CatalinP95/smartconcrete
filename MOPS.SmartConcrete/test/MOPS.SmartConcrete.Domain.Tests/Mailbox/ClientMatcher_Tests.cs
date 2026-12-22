using System;
using System.Collections.Generic;
using MOPS.SmartConcrete.ClientLists;
using MOPS.SmartConcrete.Orders;
using Xunit;

namespace MOPS.SmartConcrete.Mailbox
{
    public class ClientMatcher_Tests
    {
        private static Order NewOrder(string code, string client, string email)
        {
            var clientEntity = new ClientList { NumeClient = client, E_Mail = email };
            typeof(ClientList).GetProperty("Id")!.SetValue(clientEntity, Guid.NewGuid());
            var order = new Order { OrderCode = code, Date = new DateTime(2026, 12, 24), ClientId = clientEntity.Id, ClientListsFk = clientEntity };
            typeof(Order).GetProperty("Id")!.SetValue(order, Guid.NewGuid());
            return order;
        }

        private static readonly List<Order> Orders = new()
        {
            NewOrder("DEMO-A", "Beta Construct SRL", "office@beta-construct.ro"),
            NewOrder("DEMO-B", "Gama Instal", "demo@example.com"),
            NewOrder("DEMO-C", "Delta Imobiliare", "demo@example.com"),
        };

        [Fact]
        public void Normalize_Removes_Diacritics_Punctuation_And_Legal_Suffixes()
        {
            Assert.Equal("beta construct", ClientMatcher.Normalize("  BETA  Construct S.R.L. "));
            Assert.Equal("santierul mare", ClientMatcher.Normalize("Șantierul Mare"));
            Assert.Equal(string.Empty, ClientMatcher.Normalize(null));
        }

        [Fact]
        public void NameMatches_Accepts_Equal_Or_Containing_Names()
        {
            Assert.True(ClientMatcher.NameMatches("Beta Construct", "Beta Construct SRL"));
            Assert.True(ClientMatcher.NameMatches("Ion de la Beta Construct", "Beta Construct"));
            Assert.False(ClientMatcher.NameMatches("Beta", "Beta Construct"));
            Assert.False(ClientMatcher.NameMatches("Ion Popescu", "Beta Construct"));
        }

        [Fact]
        public void Resolve_By_Unique_Email()
        {
            var r = SenderResolver.Resolve("Office@Beta-Construct.ro", null, null, "mutati comanda", Orders);
            Assert.Equal("Beta Construct SRL", r.ClientName);
            Assert.Equal(new[] { "DEMO-A" }, r.OrderCodes);
            Assert.Equal("adresa de email", r.How);
        }

        [Fact]
        public void Shared_Email_Falls_Back_To_Sender_Name()
        {
            var r = SenderResolver.Resolve("demo@example.com", "Gama Instal", null, "la ora 9", Orders);
            Assert.Equal("Gama Instal", r.ClientName);
            Assert.Equal("numele expeditorului", r.How);
        }

        [Fact]
        public void Signature_In_Body_Identifies_Client()
        {
            var r = SenderResolver.Resolve("ion@gmail.com", "Ion", "Turnare", "Nu turnati maine.\n\nDelta Imobiliare", Orders);
            Assert.Equal("Delta Imobiliare", r.ClientName);
            Assert.Equal("mențiunea din mesaj", r.How);
        }

        [Fact]
        public void Unknown_Sender_Is_Not_Resolved()
        {
            var r = SenderResolver.Resolve("ion.popescu@gmail.com", "Ion Popescu", "Comanda", "Mutati comanda DEMO-A pe poimaine.", Orders);
            Assert.Null(r.ClientId);
            Assert.Empty(r.OrderCodes);
            Assert.StartsWith("neidentificat", r.How);
        }

        [Fact]
        public void Ambiguous_Email_Without_Other_Clues_Reports_Candidates()
        {
            var r = SenderResolver.Resolve("demo@example.com", null, null, "ok", Orders);
            Assert.Null(r.ClientId);
            Assert.Equal("neidentificat: 2 clienți posibili", r.How);
        }
    }
}
