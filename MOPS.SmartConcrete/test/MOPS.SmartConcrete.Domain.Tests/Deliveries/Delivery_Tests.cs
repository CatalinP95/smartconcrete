using MOPS.SmartConcrete.ClientLists;
using MOPS.SmartConcrete.Orders;
using MOPS.SmartConcrete.Products;
using MOPS.SmartConcrete.Stations;
using MOPS.SmartConcrete.Statuses;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace MOPS.SmartConcrete.Deliveries
{
    public class Delivery_Tests
    {
        [Fact]
        public void Delivery_Should_Create_Minimal()
        {
            var d = new Delivery
            {
                Date = new DateTime(2025, 1, 1),
                Qtty = 10,
                Qtty2 = 5,
                QttyOrder = 20,
                QttyDeliver = 15,
                QttyReturn = 0
            };

            Assert.Equal(new DateTime(2025, 1, 1), d.Date);
            Assert.Equal(10, d.Qtty);
            Assert.Equal(5, d.Qtty2);
            Assert.Equal(20, d.QttyOrder);
            Assert.Equal(15, d.QttyDeliver);
            Assert.Equal(0, d.QttyReturn);
        }

        [Fact]
        public void Delivery_Should_Set_All_Fields()
        {
            var d = new Delivery
            {
                Date = new DateTime(2025, 3, 10),
                NoticeExp = "FN.001",
                Notice2 = "FN.002",
                Qtty = 12.5m,
                Qtty2 = 7.5m,
                QttyOrder = 30,
                QttyDeliver = 20,
                QttyReturn = 1,
                Car = "B-100-XYZ",
                Driver = "Ion Popescu",
                CrtNo = 3
            };

            Assert.Equal("FN.001", d.NoticeExp);
            Assert.Equal("FN.002", d.Notice2);
            Assert.Equal("B-100-XYZ", d.Car);
            Assert.Equal("Ion Popescu", d.Driver);
            Assert.Equal(3, d.CrtNo);
        }

        [Fact]
        public void Delivery_Should_Handle_Nullable_Fields()
        {
            var d = new Delivery
            {
                NoticeExp = null,
                Notice2 = null,
                ClientId = null,
                ProductId = null,
                StationId = null,
                OrderId = null,
                StatusId = null
            };

            Assert.Null(d.NoticeExp);
            Assert.Null(d.Notice2);
            Assert.Null(d.ClientId);
            Assert.Null(d.ProductId);
            Assert.Null(d.StationId);
            Assert.Null(d.OrderId);
            Assert.Null(d.StatusId);
        }

        [Fact]
        public void Delivery_Should_Set_FK_Relationships()
        {
            var client = CreateWithId<ClientList>(Guid.NewGuid());
            client.NumeClient = "Client X";

            var product = CreateWithId<Product>(Guid.NewGuid());
            product.Name = "C20/25";

            var station = CreateWithId<Station>(Guid.NewGuid());
            station.Name = "Berceni";

            var order = CreateWithId<Order>(Guid.NewGuid());
            order.OrderCode = "ORD-900";

            var status = CreateWithId<Status>(Guid.NewGuid());
            status.Name = "Livrata";

            var d = new Delivery
            {
                ClientId = client.Id,
                ClientListsFk = client,

                ProductId = product.Id,
                ProductFk = product,

                StationId = station.Id,
                StationFk = station,

                OrderId = order.Id,
                OrderFk = order,

                StatusId = status.Id,
                StatusFk = status
            };

            Assert.Equal("Client X", d.ClientListsFk.NumeClient);
            Assert.Equal("C20/25", d.ProductFk.Name);
            Assert.Equal("Berceni", d.StationFk.Name);
            Assert.Equal("ORD-900", d.OrderFk.OrderCode);
            Assert.Equal("Livrata", d.StatusFk.Name);
        }

        [Fact]
        public void Delivery_Volume_Can_Have_Inconsistent_State()
        {
            var d = new Delivery
            {
                QttyOrder = 10,
                QttyDeliver = 50,
                Qtty = 30,
                Qtty2 = 20
            };

            Assert.True(d.QttyDeliver > d.QttyOrder);
            Assert.Equal(30, d.Qtty);
            Assert.Equal(20, d.Qtty2);
        }

        [Fact]
        public void Delivery_Should_Create_With_Id()
        {
            var id = Guid.NewGuid();
            var d = CreateWithId<Delivery>(id);

            Assert.Equal(id, d.Id);
        }

        [Fact]
        public void Delivery_Should_Calculate_Total_Quantity_Correctly()
        {
            var d = new Delivery
            {
                Qtty = 12,
                Qtty2 = 8
            };

            var total = d.Qtty + d.Qtty2;

            Assert.Equal(20, total);
        }

        [Fact]
        public void Delivery_Should_Set_Correct_Returned_Quantity()
        {
            var d = new Delivery
            {
                QttyReturn = 3
            };

            Assert.Equal(3, d.QttyReturn);
        }

        [Fact]
        public void Delivery_Should_Allow_Empty_Strings_For_Optional_Text()
        {
            var d = new Delivery
            {
                Car = "",
                Driver = ""
            };

            Assert.True(string.IsNullOrEmpty(d.Car));
            Assert.True(string.IsNullOrEmpty(d.Driver));
        }


        [Fact]
        public void Delivery_Should_Assign_Complex_FK_Chain()
        {
            var client = CreateWithId<ClientList>(Guid.NewGuid());
            var product = CreateWithId<Product>(Guid.NewGuid());
            var station = CreateWithId<Station>(Guid.NewGuid());
            var order = CreateWithId<Order>(Guid.NewGuid());
            var status = CreateWithId<Status>(Guid.NewGuid());

            var d = new Delivery
            {
                ClientListsFk = client,
                ProductFk = product,
                StationFk = station,
                OrderFk = order,
                StatusFk = status
            };

            Assert.NotNull(d.ClientListsFk);
            Assert.NotNull(d.ProductFk);
            Assert.NotNull(d.StationFk);
            Assert.NotNull(d.OrderFk);
            Assert.NotNull(d.StatusFk);
        }

        [Fact]
        public void Delivery_Should_Allow_Future_Dates()
        {
            var futureDate = DateTime.Today.AddDays(30);

            var d = new Delivery
            {
                Date = futureDate
            };

            Assert.Equal(futureDate, d.Date);
        }


        [Fact]
        public void Delivery_Should_Handle_Large_Volume_Values()
        {
            var d = new Delivery
            {
                Qtty = 5000,
                Qtty2 = 3000,
                QttyDeliver = 8000
            };

            Assert.Equal(5000, d.Qtty);
            Assert.Equal(3000, d.Qtty2);
            Assert.Equal(8000, d.QttyDeliver);
        }



        [Fact]
        public void Delivery_Should_Support_Sequential_NoticeNumbers()
        {
            var d = new Delivery
            {
                NoticeExp = "FN.500",
                Notice2 = "FN.501"
            };

            Assert.StartsWith("FN.", d.NoticeExp);
            Assert.StartsWith("FN.", d.Notice2);
        }

        [Fact]
        public void Delivery_Should_Preserve_Data_When_Cloned()
        {
            var original = new Delivery
            {
                NoticeExp = "FN.123",
                Qtty = 10,
                Qtty2 = 5,
                Car = "B-123-XYZ"
            };

            var clone = new Delivery
            {
                NoticeExp = original.NoticeExp,
                Qtty = original.Qtty,
                Qtty2 = original.Qtty2,
                Car = original.Car
            };

            Assert.Equal("FN.123", clone.NoticeExp);
            Assert.Equal(10, clone.Qtty);
            Assert.Equal(5, clone.Qtty2);
            Assert.Equal("B-123-XYZ", clone.Car);
        }
        [Fact]
        public void Delivery_Should_Keep_FKs_After_Value_Update()
        {
            var cid = Guid.NewGuid();

            var d = new Delivery
            {
                ClientId = cid
            };

            d.Qtty = 33;
            d.QttyReturn = 1;

            Assert.Equal(cid, d.ClientId);
            Assert.Equal(33, d.Qtty);
            Assert.Equal(1, d.QttyReturn);
        }

        [Fact]
        public void Delivery_Should_Handle_Negative_Return_Quantities()
        {
            var d = new Delivery
            {
                QttyReturn = -5 // model allows this (no domain rule)
            };

            Assert.Equal(-5, d.QttyReturn);
        }


        [Fact]
        public void Delivery_Should_Handle_Complex_Navigation_Graph_With_Multiple_FKs()
        {
            var client = CreateWithId<ClientList>(Guid.NewGuid());
            var product = CreateWithId<Product>(Guid.NewGuid());
            var station = CreateWithId<Station>(Guid.NewGuid());
            var order = CreateWithId<Order>(Guid.NewGuid());
            var status = CreateWithId<Status>(Guid.NewGuid());

            client.NumeClient = "CLIENT ABC";
            product.Name = "C30/37";
            station.Name = "Militari";
            order.OrderCode = "ORD-500";
            status.Name = "In livrare";

            var d = new Delivery
            {
                ClientListsFk = client,
                ProductFk = product,
                StationFk = station,
                OrderFk = order,
                StatusFk = status,
                Qtty = 11,
                Qtty2 = 4,
                NoticeExp = "FN.99",
                Notice2 = "FN.100"
            };

            Assert.Equal("CLIENT ABC", d.ClientListsFk.NumeClient);
            Assert.Equal("C30/37", d.ProductFk.Name);
            Assert.Equal("Militari", d.StationFk.Name);
            Assert.Equal("ORD-500", d.OrderFk.OrderCode);
            Assert.Equal(15, d.Qtty + d.Qtty2);
        }

        //helper 
        private T CreateWithId<T>(Guid id) where T : class, new()
        {
            var entity = new T();
            typeof(T).GetProperty("Id")!.SetValue(entity, id);
            return entity;
        }
    }
}
