using System;

using System.ComponentModel.DataAnnotations;

namespace MOPS.SmartConcrete.Products.Dtos
{
    public class GetProductForEditOutput
    {
        public CreateOrEditProductDto Product { get; set; }

        public string ItemTypeName { get; set; }

        public string MeasuringUnitName { get; set; }

    }
}