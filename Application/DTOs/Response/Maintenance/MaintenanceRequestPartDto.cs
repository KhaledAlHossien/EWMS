namespace Application.DTOs.Response.Maintenance
{
    /// <summary>قطعة مصروفة على طلب — السعر كما ثُبِّت لحظة الصرف</summary>
    public class MaintenanceRequestPartDto
    {
        public int Id { get; set; }
        public int SparePartId { get; set; }
        public string PartName { get; set; } = string.Empty;
        public string PartNumber { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public decimal UnitCost { get; set; }
        public decimal Total { get; set; }
        public string IssuedByName { get; set; } = string.Empty;
        public DateTime IssuedAt { get; set; }
    }
}
