using System;
using Volo.Abp;
using Xunit;

namespace MOPS.SmartConcrete.Supply
{
    public class SupplyOrder_Tests
    {
        private static SupplyOrder NewOrder() => new()
        {
            MaterialStockId = Guid.NewGuid(),
            MaterialCode = "ING-004",
            MaterialName = "Nisip Silicat N45",
            Unit = "kg",
            Quantity = 20000m,
            NeededBy = new DateTime(2026, 12, 25),
            OrderBy = new DateTime(2026, 12, 23),
            SupplierName = "Furnizor Nisip",
            SupplierEmail = "comenzi@nisip-furnizor.local",
            Decision = "auto",
        };

        [Fact]
        public void MarkSent_Moves_Proposed_To_Sent_And_Records_Who()
        {
            var o = NewOrder();
            var outbound = Guid.NewGuid();

            o.MarkSent("agent", outbound, new DateTime(2026, 12, 22, 10, 0, 0));

            Assert.Equal(SupplyOrderStates.Sent, o.State);
            Assert.Equal("agent", o.SentBy);
            Assert.Equal(outbound, o.OutboundMessageId);
            Assert.True(o.IsPending);
        }

        [Fact]
        public void MarkSent_Twice_Is_Refused()
        {
            var o = NewOrder();
            o.MarkSent("agent", null, DateTime.Now);

            var ex = Assert.Throws<BusinessException>(() => o.MarkSent("dispecer", null, DateTime.Now));
            Assert.Equal("SmartConcrete:SupplyOrderNotProposed", ex.Code);
        }

        [Fact]
        public void Confirmed_Reply_Keeps_Need_Covered()
        {
            var o = NewOrder();
            o.MarkSent("agent", null, DateTime.Now);

            var atRisk = o.ApplySupplierReply(SupplyOutcomes.Confirmed, new DateTime(2026, 12, 25), null, null, Guid.NewGuid());

            Assert.False(atRisk);
            Assert.Equal(SupplyOrderStates.Confirmed, o.State);
            Assert.Equal(20000m, o.ExpectedQuantity);
            Assert.Equal(new DateTime(2026, 12, 25), o.ExpectedDate);
        }

        [Fact]
        public void Delayed_After_NeededBy_Puts_Need_At_Risk()
        {
            var o = NewOrder();
            o.MarkSent("agent", null, DateTime.Now);

            var atRisk = o.ApplySupplierReply(SupplyOutcomes.Delayed, new DateTime(2026, 12, 27), null, "camion defect", Guid.NewGuid());

            Assert.True(atRisk);
            Assert.Equal(SupplyOrderStates.Delayed, o.State);
            Assert.Equal(new DateTime(2026, 12, 27), o.ExpectedDate);
            Assert.Equal("camion defect", o.SupplierNote);
        }

        [Fact]
        public void Delayed_Within_NeededBy_Is_Not_A_Problem()
        {
            var o = NewOrder();
            o.MarkSent("agent", null, DateTime.Now);

            var atRisk = o.ApplySupplierReply(SupplyOutcomes.Delayed, new DateTime(2026, 12, 24), null, null, Guid.NewGuid());

            Assert.False(atRisk);
            Assert.Equal(SupplyOrderStates.Delayed, o.State);
        }

        [Fact]
        public void Partial_Reply_Is_At_Risk_Only_When_Short()
        {
            var full = NewOrder();
            full.MarkSent("agent", null, DateTime.Now);
            Assert.False(full.ApplySupplierReply(SupplyOutcomes.Partial, null, 20000m, null, Guid.NewGuid()));

            var partial = NewOrder();
            partial.MarkSent("agent", null, DateTime.Now);
            Assert.True(partial.ApplySupplierReply(SupplyOutcomes.Partial, null, 12000m, null, Guid.NewGuid()));
            Assert.Equal(12000m, partial.ExpectedQuantity);
        }

        [Fact]
        public void Rejected_Reply_Closes_The_Order_And_Flags_Risk()
        {
            var o = NewOrder();
            o.MarkSent("agent", null, DateTime.Now);

            Assert.True(o.ApplySupplierReply(SupplyOutcomes.Rejected, null, null, null, Guid.NewGuid()));
            Assert.Equal(SupplyOrderStates.Rejected, o.State);
            Assert.False(o.IsPending);
        }

        [Fact]
        public void Delivered_Only_From_A_Pending_State()
        {
            var o = NewOrder();
            o.MarkSent("agent", null, DateTime.Now);
            o.MarkDelivered(new DateTime(2026, 12, 25, 7, 0, 0));
            Assert.Equal(SupplyOrderStates.Delivered, o.State);
            Assert.NotNull(o.DeliveredAt);

            var ex = Assert.Throws<BusinessException>(() => o.MarkDelivered(DateTime.Now));
            Assert.Equal("SmartConcrete:SupplyOrderNotPending", ex.Code);
        }

        [Fact]
        public void Reject_By_Dispatcher_Records_Who()
        {
            var o = NewOrder();
            o.Reject("dispecer");
            Assert.Equal(SupplyOrderStates.Rejected, o.State);
            Assert.Equal("dispecer", o.SentBy);
        }
    }
}
