namespace Application.DTOs.Request.Maintenance
{
    /// <summary>إدخال: استلام قطع بتاريخها وسعرها ومصدرها</summary>
    public class ReceiveSparePartDto
    {
        public decimal Quantity { get; set; }
        public decimal UnitCost { get; set; }
        public DateTime? Date { get; set; }
        public string Source { get; set; } = string.Empty;
    }
}
