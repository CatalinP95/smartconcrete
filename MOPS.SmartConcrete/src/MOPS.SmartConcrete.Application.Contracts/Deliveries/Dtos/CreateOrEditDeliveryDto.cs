using System;


namespace MOPS.SmartConcrete.Deliveries.Dtos
{
    public class CreateOrEditDeliveryDto 
    {
        public Guid? Id { get; set; }
        public DateTime Date { get; set; }

        public string? NoticeExp { get; set; }

        public decimal Qtty { get; set; }

        public decimal Qtty2 { get; set; }

        public string? Notice2 { get; set; }

        public int CrtNo { get; set; }

        public decimal QttyOrder { get; set; }

        public string? Address { get; set; }

        public decimal QttyDeliver { get; set; }


        public decimal QttyReturn { get; set; }

        public Guid? ClientId { get; set; }

        public Guid? ProductId { get; set; }

        public Guid? StationId { get; set; }

        public string? Car { get; set; }

        public string? Driver { get; set; }

        public Guid? StatusId { get; set; }

        public Guid? OrderId { get; set; }
        public bool? isReadOnly { get; set; }

    }
}