
using System;
using Volo.Abp.Application.Dtos;

namespace MOPS.SmartConcrete.Deliveries.Dtos
{
    public class GetAllDeliveriesInput : PagedAndSortedResultRequestDto
    {
        public string Filter { get; set; }

        public DateTime? MaxDateFilter { get; set; }
        public DateTime? MinDateFilter { get; set; }

        public string CodeFilter { get; set; }

        public string NoticeExpFilter { get; set; }

        public decimal? MaxQttyFilter { get; set; }
        public decimal? MinQttyFilter { get; set; }

        public string Notice1Filter { get; set; }

        public string Notice2Filter { get; set; }

        public int? MaxCrtNoFilter { get; set; }
        public int? MinCrtNoFilter { get; set; }

        public decimal? MaxQttyOrderFilter { get; set; }
        public decimal? MinQttyOrderFilter { get; set; }

        public string AddressFilter { get; set; }

        public decimal? MaxQttyDeliverFilter { get; set; }
        public decimal? MinQttyDeliverFilter { get; set; }

        public string PumpFilter { get; set; }

        public decimal? MaxQttyReturnFilter { get; set; }
        public decimal? MinQttyReturnFilter { get; set; }

        public string ClientDisplayPropertyFilter { get; set; }

        public string ProductProductFilter { get; set; }


        public string CarLicensePlateFilter { get; set; }

        public string DriverDisplayPropertyFilter { get; set; }

        public string OrderOrderCodeFilter { get; set; }

    }
}