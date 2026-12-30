using Application.DTOs.Request.EngineeringSupervision;

namespace Application.DTOs.Response.EngineeringSupervision
{
    public class SupervisionSettingsDto
    {
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        /// <summary>false = لم يحفظ الفرع إعداداته بعد وهذه القيم الافتراضية</summary>
        public bool IsSaved { get; set; }
        public SupervisionTermsDto Terms { get; set; } = new();
        /// <summary>ينبّه بعد كم يوماً بلا تحديث على مشروع جارٍ</summary>
        public int StaleProjectDays { get; set; }
        /// <summary>مهلة إدخال نتائج الزيارة بعد العودة، ثم يُذكَّر بها</summary>
        public int VisitEntryDays { get; set; }
        /// <summary>كم يوماً بعد المباشرة يُنتظر بدء المقاول بالعمل؛ يُنبَّه قبل نهايتها إن لم يظهر في زيارة أو محضر حصر</summary>
        public int ContractorStartDays { get; set; }
        public int GuaranteeFirstAlertDays { get; set; }
        public int GuaranteeSecondAlertDays { get; set; }
        /// <summary>ما تبدأ به كل عملية تعاقد جديدة</summary>
        public SupervisionContractingSettingsDto Contracting { get; set; } = new();
        public string? UpdatedByName { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[]? RowVersion { get; set; }
        public bool CanEdit { get; set; }
    }
}
