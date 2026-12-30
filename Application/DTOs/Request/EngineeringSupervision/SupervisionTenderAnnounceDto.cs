namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>الإعلان (أو طلب عروض الأسعار): يبدأ استلام العروض</summary>
    public class SupervisionTenderAnnounceDto
    {
        public string? AnnouncementNumber { get; set; }
        /// <summary>بداية التقديم ونهايته بالساعة</summary>
        public DateTime OpensAt { get; set; }
        public DateTime ClosesAt { get; set; }
        public string? ReceivingPlace { get; set; }
        /// <summary>null = كما في الطلب؛ وما أُرسل يحل محله</summary>
        public string? InquiryContact { get; set; }
        /// <summary>القرار المعلل بمدة أقصر من الإعدادات</summary>
        public string? ShortPeriodReason { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
