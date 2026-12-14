namespace Application.DTOs.Response.Maintenance
{
    public class SparePartMovementDto
    {
        public int Id { get; set; }
        public int Type { get; set; }
        public string TypeAr { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public decimal UnitCost { get; set; }
        public decimal BalanceAfter { get; set; }
        public DateTime Date { get; set; }
        public string Note { get; set; } = string.Empty;
        public int? MaintenanceRequestId { get; set; }
        public string? RequestNumber { get; set; }
        public string UserName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
