using Domain.Entities.Identity;
using Domain.Entities.Organization;

namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>
    /// إعدادات الإشراف: سطر واحد لكل فرع إشراف (المفتاح رقم الفرع). بلا سطر = القيم الافتراضية في SupervisionRules.DefaultSettings.
    /// ملفات الفرع متعارضة في النسب والمدد، فهي قيم يعدّلها المخوَّل لا ثوابت في الكود.
    /// </summary>
    public class SupervisionSettings : ISupervisionTerms
    {
        public int BranchId { get; set; }
        public Branch Branch { get; set; } = null!;

        public decimal DailyPenaltyPercent { get; set; }
        public int? PenaltyDoublesEveryDays { get; set; }
        public decimal PenaltyCapPercent { get; set; }
        public int? MaxDelayDays { get; set; }
        public decimal FinalGuaranteePercent { get; set; }
        public decimal RetentionPercent { get; set; }
        public decimal ChangeLimitPercent { get; set; }
        public int WarrantyMonths { get; set; }

        /// <summary>ينبّه المتابع بعد كم يوماً بلا أي تحديث على مشروع جارٍ</summary>
        public int StaleProjectDays { get; set; }
        /// <summary>مهلة إدخال نتائج الزيارة الميدانية بعد العودة، ثم يُذكَّر بها</summary>
        public int VisitEntryDays { get; set; }
        /// <summary>التنبيهان قبل انتهاء الكفالة: الأول أبعد من الثاني</summary>
        public int GuaranteeFirstAlertDays { get; set; }
        public int GuaranteeSecondAlertDays { get; set; }

        public int? UpdatedByUserId { get; set; }
        public User? UpdatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];
    }
}
