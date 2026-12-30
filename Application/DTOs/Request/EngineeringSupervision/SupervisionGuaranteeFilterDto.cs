namespace Application.DTOs.Request.EngineeringSupervision
{
    public class SupervisionGuaranteeFilterDto
    {
        /// <summary>رقم الكفالة أو المصرف أو المقاول أو كود المشروع</summary>
        public string? Search { get; set; }
        public int? Status { get; set; }
        public int? Kind { get; set; }
        public int? Currency { get; set; }
        public int? BranchId { get; set; }
        public int? ProjectId { get; set; }
        public int? ContractId { get; set; }
        public int? TenderId { get; set; }
        public int? BidId { get; set; }
        /// <summary>المحجوزة التي تنتهي خلال هذا العدد من الأيام (والمنتهية)</summary>
        public int? ExpiringWithinDays { get; set; }
        /// <summary>true = المحجوزة التي انتهت مدتها، false = ما لم تنتهِ</summary>
        public bool? Expired { get; set; }
        /// <summary>
        /// true = المحجوزة التي انتهت الحاجة إليها (عرضها خرج من المنافسة، أو عقدها استُلم نهائياً أو فُسخ أو أُلغي)، false = المحجوزة التي
        /// ما زالت لازمة. بها وبالنوع والعملة تطابق القائمة أعداد لوحة التعاقد
        /// </summary>
        public bool? Releasable { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}
