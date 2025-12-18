using System;
using System.Collections.Generic;

namespace MOPS.SmartConcrete.Orders
{
    public class GetPredictionNextWeek
    {
        public List<PredictionByItem> PredictionByItem { get; set; }
    }

    public class PredictionByItem
    {

        public Guid ProductId { get; set; }
        public string ProductName { get; set; }
        public decimal PredictedConsumption { get; set; }
    }
}