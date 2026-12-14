namespace Application.DTOs.Response.Maintenance
{
    public class SparePartResponseDto
    {
        public int Id { get; set; }
        public int DepartmentId { get; set; }
        public string DepartmentName { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;
        public string PartNumber { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;

        public decimal Quantity { get; set; }
        public decimal MinQuantity { get; set; }
        public decimal AverageCost { get; set; }
        /// <summary>قيمة الرصيد = الكمية × متوسط السعر</summary>
        public decimal StockValue { get; set; }
        /// <summary>تحت الحد الأدنى (والحد أكبر من صفر)</summary>
        public bool IsLow { get; set; }

        public List<NamedRefDto> DeviceTypes { get; set; } = [];
        public List<NamedRefDto> DeviceCompanies { get; set; } = [];

        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
