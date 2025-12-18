using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.Domain.Entities;

namespace MOPS.SmartConcrete.Orders
{
    public class WeeklyProductConsumption :Entity<int>
    {
        public DateTime WeekStart { get; set; }
        public DateTime WeekEnd { get; set; }
        public Guid ProductId { get; set; }
        public string ProductName { get; set; }
        public decimal TotalConsumed { get; set; }
    }
}
