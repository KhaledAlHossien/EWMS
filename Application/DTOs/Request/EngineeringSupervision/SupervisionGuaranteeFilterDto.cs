namespace Application.DTOs.Request.EngineeringSupervision
{
    public class SupervisionGuaranteeFilterDto
    {
        /// <summary>رقم الكفالة أو المصرف أو المقاول أو كود المشروع</summary>
        public string? Search { get; set; }
        public int? Status { get; set; }
        public int? Kind { get; set; }
        public int? BranchId { get; set; }
        public int? ProjectId { get; set; }
        public int? ContractId { get; set; }
        public int? TenderId { get; set; }
        public int? BidId { get; set; }
        /// <summary>المحجوزة التي تنتهي خلال هذا العدد من الأيام (والمنتهية)</summary>
        public int? ExpiringWithinDays { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}
