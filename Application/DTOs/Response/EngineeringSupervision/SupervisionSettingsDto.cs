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
        /// <summary>مهلة إدخال نتائج الزيارة بعد العودة (تُستعمل في المرحلة 2)</summary>
        public int VisitEntryDays { get; set; }
        public int GuaranteeFirstAlertDays { get; set; }
        public int GuaranteeSecondAlertDays { get; set; }
        public string? UpdatedByName { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[]? RowVersion { get; set; }
        public bool CanEdit { get; set; }
    }
}
