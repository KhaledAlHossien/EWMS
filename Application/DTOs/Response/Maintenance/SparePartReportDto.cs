namespace Application.DTOs.Response.Maintenance
{
    public class SparePartReportDto
    {
        public DateTime From { get; set; }
        public DateTime To { get; set; }

        public int PartsCount { get; set; }
        public int LowStockCount { get; set; }
        public decimal StockValue { get; set; }
        /// <summary>تكلفة القطع المصروفة في الفترة</summary>
        public decimal IssuedCost { get; set; }

        /// <summary>أكثر القطع صرفاً في الفترة</summary>
        public List<SparePartUsageDto> MostUsed { get; set; } = [];
        /// <summary>أعلى الأجهزة تكلفة على مدى عمرها</summary>
        public List<DeviceCostDto> DeviceCosts { get; set; } = [];
    }
}
