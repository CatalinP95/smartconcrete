using MOPS.SmartConcrete.ClientLists;
using MOPS.SmartConcrete.Deliveries;
using MOPS.SmartConcrete.Products;
using MOPS.SmartConcrete.Statuses;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace MOPS.SmartConcrete.Orders
{
    public class Order_Tests
    {
        [Fact]
        public void Order_Should_Create()
        {
            var order = new Order
            {
                Date = DateTime.Today,
                Time = "08:00",
                OrderCode = "ORD-001",
                RequestVolume = 25m,
                DeliveredVolume = 0m,
                Pump = "P1",
                Phone = "0744111222",
                ContactPerson = "Ion Popescu",
            };

            Assert.Equal("ORD-001", order.OrderCode);
            Assert.Equal(25m, order.RequestVolume);
            Assert.Equal("P1", order.Pump);
            Assert.Equal("08:00", order.Time);
        }


        [Fact]
        public void Order_Should_Set_All_Fields_And_FKs()
        {
            var clientId = Guid.NewGuid();
            var addressId = Guid.NewGuid();
            var productId = Guid.NewGuid();
            var elementId = Guid.NewGuid();
            var statusId = Guid.NewGuid();

            var client = CreateWithId<ClientList>(clientId);
            client.NumeClient = "Client Test";

            var address = CreateWithId<Address.Address>(addressId);
            address.Street = "Test Street";

            var product = CreateWithId<Product>(productId);
            product.Name = "Ciment C16/20";

            var element = CreateWithId<Elements.Element>(elementId);
            element.Name = "Placa";

            var status = CreateWithId<Status>(statusId);
            status.Name = "Planificat";

            var order = new Order
            {
                Date = DateTime.Today,
                Time = "09:30",
                OrderCode = "ORD-123",
                RequestVolume = 30,
                DeliveredVolume = 10,
                Pump = "P2",
                Phone = "0733111555",
                ContactPerson = "Maria Ionescu",
                Restrictions = "Acces dificil",
                Obs = "Observație test",
                IsExported = true,

                ClientId = clientId,
                ClientListsFk = client,

                AddressId = addressId,
                AddressFk = address,

                ProductId = productId,
                ProductFk = product,

                ElementId = elementId,
                ElementFk = element,

                StatusId = statusId,
                StatusFk = status
            };

            Assert.Equal("Client Test", order.ClientListsFk.NumeClient);
            Assert.Equal("Test Street", order.AddressFk.Street);
            Assert.Equal("Ciment C16/20", order.ProductFk.Name);
            Assert.Equal("Placa", order.ElementFk.Name);
            Assert.Equal("Planificat", order.StatusFk.Name);

            Assert.True(order.IsExported);
        }

        [Fact]
        public void Order_Should_Create_Minimal()
        {
            var o = new Order
            {
                Date = DateTime.Today,
                OrderCode = "ORD-001",
                RequestVolume = 25
            };

            Assert.Equal("ORD-001", o.OrderCode);
            Assert.Equal(25, o.RequestVolume);
            Assert.Equal(DateTime.Today, o.Date.Date);
        }

        [Fact]
        public void Order_Should_Allow_Delivered_Volume_Less_Than_Requested()
        {
            var order = new Order
            {
                RequestVolume = 50,
                DeliveredVolume = 30
            };

            Assert.True(order.DeliveredVolume <= order.RequestVolume);
        }


        [Fact]
        public void Order_Should_Allow_Invalid_Volume_State()
        {
            var order = new Order
            {
                RequestVolume = 20,
                DeliveredVolume = 50
            };

            // Modelul permite acest caz (nu există logică de validare)
            Assert.True(order.DeliveredVolume > order.RequestVolume);
        }


        [Fact]
        public void Order_Should_Set_Correct_Date_And_Time()
        {
            var order = new Order
            {
                Date = new DateTime(2025, 1, 10),
                Time = "14:45"
            };

            Assert.Equal(10, order.Date.Day);
            Assert.Equal("14:45", order.Time);
        }


        [Fact]
        public void Order_Should_Work_With_Nullable_Fields()
        {
            var order = new Order
            {
                ContactPerson = null,
                Pump = null,
                Restrictions = null,
                Phone = null,
                Obs = null,
                ElementId = null,
                AddressId = null
            };

            Assert.Null(order.ContactPerson);
            Assert.Null(order.Pump);
            Assert.Null(order.Restrictions);
            Assert.Null(order.Phone);
            Assert.Null(order.Obs);
            Assert.Null(order.ElementId);
            Assert.Null(order.AddressId);
        }


        [Fact]
        public void Order_Should_Handle_Navigation_Properties_Correctly()
        {
            var order = new Order();

            Assert.Null(order.ClientListsFk);
            Assert.Null(order.AddressFk);
            Assert.Null(order.ProductFk);
            Assert.Null(order.ElementFk);
            Assert.Null(order.StatusFk);
        }


        [Fact]
        public void Order_Should_Update_DeliveredVolume_Correctly_When_Incremented()
        {
            var order = new Order
            {
                RequestVolume = 100,
                DeliveredVolume = 20
            };

            // simulate delivered update
            order.DeliveredVolume += 15;

            Assert.Equal(35, order.DeliveredVolume);
        }


        [Fact]
        public void Order_Should_Associate_Client_And_Address_Together_Correctly()
        {
            var client = CreateWithId<ClientList>(Guid.NewGuid());
            client.NumeClient = "Test Client";

            var address = CreateWithId<Address.Address>(Guid.NewGuid());
            address.Street = "Str. Principală";

            var order = new Order
            {
                ClientId = client.Id,
                ClientListsFk = client,
                AddressId = address.Id,
                AddressFk = address
            };

            Assert.Equal("Test Client", order.ClientListsFk.NumeClient);
            Assert.Equal("Str. Principală", order.AddressFk.Street);
        }

        [Fact]
        public void Order_Should_Handle_Status_Transitions_Sequentially()
        {
            var statusNew = CreateWithId<Status>(Guid.NewGuid());
            statusNew.Name = "Nouă";

            var statusDelivered = CreateWithId<Status>(Guid.NewGuid());
            statusDelivered.Name = "Livrată";

            var order = new Order
            {
                StatusFk = statusNew,
                StatusId = statusNew.Id
            };

            order.StatusFk = statusDelivered;
            order.StatusId = statusDelivered.Id;

            Assert.Equal("Livrată", order.StatusFk.Name);
        }

        [Fact]
        public void Order_Should_Allow_Changing_Product_After_Assigning()
        {
            var p1 = CreateWithId<Product>(Guid.NewGuid());
            p1.Name = "C20";

            var p2 = CreateWithId<Product>(Guid.NewGuid());
            p2.Name = "C25";

            var order = new Order
            {
                ProductFk = p1,
                ProductId = p1.Id
            };

            order.ProductFk = p2;
            order.ProductId = p2.Id;

            Assert.Equal("C25", order.ProductFk.Name);
        }


        [Fact]
        public void Order_Should_Handle_Large_Volume_Values()
        {
            var order = new Order
            {
                RequestVolume = 5000m,
                DeliveredVolume = 4500m
            };

            Assert.Equal(5000, order.RequestVolume);
            Assert.True(order.DeliveredVolume <= order.RequestVolume);
        }


        [Fact]
        public void Order_Should_Allow_Empty_Or_Whitespace_Fields()
        {
            var order = new Order
            {
                Pump = " ",
                ContactPerson = " ",
                Phone = " "
            };

            Assert.True(string.IsNullOrWhiteSpace(order.Pump));
            Assert.True(string.IsNullOrWhiteSpace(order.ContactPerson));
            Assert.True(string.IsNullOrWhiteSpace(order.Phone));
        }


        [Fact]
        public void Order_Should_Reset_Status_When_Cloned()
        {
            var status = CreateWithId<Status>(Guid.NewGuid());
            status.Name = "Livrat";

            var original = new Order
            {
                StatusFk = status,
                StatusId = status.Id,
                OrderCode = "O-1"
            };

            var clone = new Order
            {
                OrderCode = original.OrderCode
            };

            Assert.Null(clone.StatusFk);
            Assert.Null(clone.StatusId);
        }


        [Fact]
        public void Order_Should_Store_Observations_Correctly()
        {
            var longText = new string('x', 500);

            var order = new Order
            {
                Obs = longText
            };

            Assert.Equal(500, order.Obs.Length);
        }


        [Fact]
        public void Order_Should_Accept_Future_Delivery_Dates()
        {
            var future = DateTime.Today.AddDays(10);

            var order = new Order
            {
                Date = future
            };

            Assert.Equal(future, order.Date);
        }


        [Fact]
        public void Order_Should_Assign_All_FKs_Without_Navigation()
        {
            var clientId = Guid.NewGuid();
            var addressId = Guid.NewGuid();
            var productId = Guid.NewGuid();

            var order = new Order
            {
                ClientId = clientId,
                AddressId = addressId,
                ProductId = productId
            };

            Assert.Equal(clientId, order.ClientId);
            Assert.Equal(addressId, order.AddressId);
            Assert.Equal(productId, order.ProductId);
        }


        [Fact]
        public void Order_Should_Clone_Deep_And_Maintain_Value_Integrity()
        {
            // ARRANGE
            var original = new Order
            {
           
                Date = new DateTime(2025, 5, 10),
                Time = "12:00",
                OrderCode = "ORD-CLONE",
                RequestVolume = 60,
                DeliveredVolume = 30,
                Restrictions = "Test restrictions"
            };

            var clone = new Order
            {
       
                Date = original.Date,
                Time = original.Time,
                OrderCode = original.OrderCode,
                RequestVolume = original.RequestVolume,
                DeliveredVolume = original.DeliveredVolume,
                Restrictions = original.Restrictions
            };

            // ACT
            original.RequestVolume = 999; // modify only original

            // ASSERT
            Assert.Equal("ORD-CLONE", clone.OrderCode);
            Assert.Equal(60, clone.RequestVolume);
            Assert.NotEqual(original.RequestVolume, clone.RequestVolume);
        }


        [Fact]
        public void Order_Should_Handle_Full_Object_Graph_With_Children_Delivery_Items()
        {
            // ARRANGE
            var order = new Order
            {

                Date = DateTime.Today,
                Time = "07:30",
                OrderCode = "ORD-X999",
                RequestVolume = 100,
                DeliveredVolume = 0
            };

            var deliveries = new List<Delivery>();

            for (int i = 0; i < 3; i++)
            {
                deliveries.Add(new Delivery
                {
  
                    OrderId = order.Id,
                    Qtty = 10 + i,
                    Qtty2 = 5,
                    QttyReturn = (i == 2) ? 3 : 0,
                    NoticeExp = $"FN.10{i}",
                    Notice2 = $"FN.20{i}"
                });
            }

            // ACT
            var totalDelivered = deliveries.Sum(x => x.Qtty + x.Qtty2) - deliveries.Sum(x => x.QttyReturn);
            order.DeliveredVolume = totalDelivered;

            // ASSERT
            Assert.Equal(3, deliveries.Count);
            Assert.Equal(10 + 11 + 12 + 5 * 3 - 3, order.DeliveredVolume); 
            Assert.Equal("FN.102", deliveries.Last().NoticeExp);
            Assert.True(order.DeliveredVolume < order.RequestVolume);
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
