using System;
using MOPS.SmartConcrete.Orders;
using Volo.Abp;
using Xunit;

namespace MOPS.SmartConcrete.OrderConstraints
{
    public class OrderConstraint_Negotiation_Tests
    {
        private static Order NewOrder()
        {
            var order = new Order { Date = new DateTime(2026, 12, 25), Time = "08:30", OrderCode = "DEMO-D1", RequestVolume = 30m };
            typeof(Order).GetProperty("Id")!.SetValue(order, Guid.NewGuid());
            return order;
        }

        private static OrderConstraint Negotiating(Order order) => new()
        {
            OrderId = order.Id,
            OrderCode = order.OrderCode,
            Type = OrderConstraintTypes.Postpone,
            State = OrderConstraintStates.Negotiating,
            Decision = OrderConstraintDecisions.Negotiate,
            SourceMessage = "mutați pe 26.12 la 9",
            ReceivedAt = new DateTime(2026, 12, 22, 9, 0, 0),
            ProposedDate = new DateTime(2026, 12, 26),
            ProposedTime = "09:00",
            CapacityNote = "Depășit: stația Bc la 09:00 are 40/40 mc",
            Alternatives = "[{\"Date\":\"2026-12-26\",\"Time\":\"11:00\",\"Station\":\"Bc\",\"Note\":\"\"}]",
        };

        [Fact]
        public void Negotiating_Constraint_Is_Open_But_Not_Proposed()
        {
            var c = Negotiating(NewOrder());
            Assert.True(c.IsOpen);
            Assert.NotEqual(OrderConstraintStates.Proposed, c.State);
        }

        [Fact]
        public void Accepted_Negotiation_Is_Resolved_Without_Touching_The_Order()
        {
            var order = NewOrder();
            var c = Negotiating(order);

            c.CloseNegotiation(accepted: true);

            Assert.Equal(OrderConstraintStates.Resolved, c.State);
            Assert.Equal(new DateTime(2026, 12, 25), order.Date);
            Assert.Equal("08:30", order.Time);
        }

        [Fact]
        public void Declined_Negotiation_Is_Rejected()
        {
            var c = Negotiating(NewOrder());
            c.CloseNegotiation(accepted: false);
            Assert.Equal(OrderConstraintStates.Rejected, c.State);
        }

        [Fact]
        public void CloseNegotiation_Requires_Negotiating_State()
        {
            var c = Negotiating(NewOrder());
            c.State = OrderConstraintStates.Proposed;

            var ex = Assert.Throws<BusinessException>(() => c.CloseNegotiation(true));
            Assert.Equal("SmartConcrete:ConstraintNotNegotiating", ex.Code);
        }

        [Fact]
        public void Dispatcher_Can_Force_A_Negotiating_Postpone()
        {
            var order = NewOrder();
            var c = Negotiating(order);

            c.ApplyTo(order, null);

            Assert.Equal(OrderConstraintStates.Applied, c.State);
            Assert.Equal(new DateTime(2026, 12, 26), order.Date);
            Assert.Equal("09:00", order.Time);
        }

        [Fact]
        public void Dispatcher_Can_Reject_A_Negotiating_Postpone()
        {
            var c = Negotiating(NewOrder());
            c.Reject();
            Assert.Equal(OrderConstraintStates.Rejected, c.State);
        }

        [Fact]
        public void Risk_From_An_External_Event_Is_Only_Acknowledged()
        {
            var order = NewOrder();
            var c = new OrderConstraint
            {
                OrderId = order.Id,
                OrderCode = order.OrderCode,
                Type = OrderConstraintTypes.Risk,
                SourceMessage = "Ploaie torențială",
                ReceivedAt = DateTime.Now,
                ExternalEventId = Guid.NewGuid(),
            };

            c.ApplyTo(order, null);

            Assert.Equal(OrderConstraintStates.Applied, c.State);
            Assert.Equal(new DateTime(2026, 12, 25), order.Date);
            Assert.Equal(30m, order.RequestVolume);
        }
    }
}
