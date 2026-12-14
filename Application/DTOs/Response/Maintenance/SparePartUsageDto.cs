namespace Application.DTOs.Response.Maintenance
{
    public class SparePartUsageDto
    {
        public int SparePartId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public decimal Cost { get; set; }
    }
}
