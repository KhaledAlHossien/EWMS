namespace Application.DTOs.Request.EngineeringSupervision
{
    public class SupervisionProjectFilterDto
    {
        /// <summary>الكود أو الاسم أو الجهة المالكة أو رقم أمر التنفيذ</summary>
        public string? Search { get; set; }
        public int? Status { get; set; }
        /// <summary>لنظرة المؤسسة</summary>
        public int? BranchId { get; set; }
        public int? ExecutingBranchId { get; set; }
        /// <summary>مشاريع موقع واحد (صفحة الموقع والخريطة)</summary>
        public int? SiteId { get; set; }
        public int? FollowerUserId { get; set; }
        /// <summary>مشاريعي: أنا متابعها</summary>
        public bool Mine { get; set; }
        public string? GovernorateCode { get; set; }
        public int? WorkType { get; set; }
        /// <summary>من تاريخ أمر التنفيذ وإليه</summary>
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}
