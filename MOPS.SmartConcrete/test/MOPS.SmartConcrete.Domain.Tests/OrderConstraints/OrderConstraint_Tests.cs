using System;
using MOPS.SmartConcrete.Orders;
using Volo.Abp;
using Xunit;

namespace MOPS.SmartConcrete.OrderConstraints
{
    public class OrderConstraint_Tests
    {
        private static Order NewOrder()
        {
            var order = new Order { Date = new DateTime(2026, 11, 27), Time = "10:30", OrderCode = "C1042", RequestVolume = 36m };
            typeof(Order).GetProperty("Id")!.SetValue(order, Guid.NewGuid());
            return order;
        }

        private static OrderConstraint NewConstraint(Order order, string type) => new()
        {
            OrderId = order.Id,
            OrderCode = order.OrderCode,
            Type = type,
            SourceMessage = "mesaj",
            ReceivedAt = new DateTime(2026, 11, 26, 9, 0, 0),
        };

        [Fact]
        public void Postpone_Should_Move_Date_And_Time()
        {
            var order = NewOrder();
            var c = NewConstraint(order, OrderConstraintTypes.Postpone);
            c.ProposedDate = new DateTime(2026, 11, 30);
            c.ProposedTime = "09:00";

            c.ApplyTo(order, null);

            Assert.Equal(new DateTime(2026, 11, 30), order.Date);
            Assert.Equal("09:00", order.Time);
            Assert.Equal(OrderConstraintStates.Applied, c.State);
        }

        [Fact]
        public void Postpone_With_Only_Time_Should_Keep_Date()
        {
            var order = NewOrder();
            var c = NewConstraint(order, OrderConstraintTypes.Postpone);
            c.ProposedTime = "12:00";

            c.ApplyTo(order, null);

            Assert.Equal(new DateTime(2026, 11, 27), order.Date);
            Assert.Equal("12:00", order.Time);
        }

        [Fact]
        public void VolumeChange_Should_Set_RequestVolume()
        {
            var order = NewOrder();
            var c = NewConstraint(order, OrderConstraintTypes.VolumeChange);
            c.ProposedVolume = 40m;

            c.ApplyTo(order, null);

            Assert.Equal(40m, order.RequestVolume);
        }

        [Fact]
        public void VolumeChange_Without_Volume_Should_Throw()
        {
            var order = NewOrder();
            var c = NewConstraint(order, OrderConstraintTypes.VolumeChange);

            Assert.Throws<BusinessException>(() => c.ApplyTo(order, null));
            Assert.Equal(36m, order.RequestVolume);
        }

        [Fact]
        public void Cancel_Should_Set_Cancelled_Status()
        {
            var order = NewOrder();
            var cancelled = Guid.NewGuid();
            var c = NewConstraint(order, OrderConstraintTypes.Cancel);

            c.ApplyTo(order, cancelled);

            Assert.Equal(cancelled, order.StatusId);
        }

        [Fact]
        public void Cancel_Without_Status_Should_Throw()
        {
            var order = NewOrder();
            var c = NewConstraint(order, OrderConstraintTypes.Cancel);

            Assert.Throws<BusinessException>(() => c.ApplyTo(order, null));
        }

        [Fact]
        public void Restriction_Should_Stay_Active_Until_Resolved()
        {
            var order = NewOrder();
            order.Restrictions = "Acces doar prin poarta din spate";
            var c = NewConstraint(order, OrderConstraintTypes.Restriction);
            c.Description = "Armătura nu e recepționată";

            c.ApplyTo(order, null);
            Assert.Equal(OrderConstraintStates.Active, c.State);
            Assert.Equal("Acces doar prin poarta din spate; Armătura nu e recepționată", order.Restrictions);

            c.Resolve(order);
            Assert.Equal(OrderConstraintStates.Resolved, c.State);
            Assert.Equal("Acces doar prin poarta din spate", order.Restrictions);
        }

        [Fact]
        public void Applied_Constraint_Cannot_Be_Applied_Or_Rejected_Again()
        {
            var order = NewOrder();
            var c = NewConstraint(order, OrderConstraintTypes.Confirmation);
            c.ApplyTo(order, null);

            Assert.Throws<BusinessException>(() => c.ApplyTo(order, null));
            Assert.Throws<BusinessException>(() => c.Reject());
        }

        [Fact]
        public void Constraint_For_Other_Order_Should_Throw()
        {
            var c = NewConstraint(NewOrder(), OrderConstraintTypes.Confirmation);

            Assert.Throws<BusinessException>(() => c.ApplyTo(NewOrder(), null));
        }

        [Fact]
        public void Constraint_Without_Order_Should_Throw()
        {
            var order = NewOrder();
            var c = NewConstraint(order, OrderConstraintTypes.Cancel);
            c.OrderId = null;

            Assert.Throws<BusinessException>(() => c.ApplyTo(order, Guid.NewGuid()));
        }
    }
}
