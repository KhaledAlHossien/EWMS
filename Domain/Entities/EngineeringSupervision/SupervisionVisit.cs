using Domain.Entities.Identity;
using Domain.Enums.EngineeringSupervision;

namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>
    /// زيارة ميدانية (P_03): تُسجَّل قبل الخروج فتأخذ رقمها وتُطبع ورقتها، ثم تُدخل نتائجها بعد العودة (النظام داخلي بلا
    /// إنترنت). زيارات كادر الفرع التنفيذي تُسجَّل هنا أيضاً من ورقتها الواردة، ومثلها كشف لجنة الجودة (PC_02_02).
    /// </summary>
    public class SupervisionVisit
    {
        /// <summary>رقم الوثيقة نفسه</summary>
        public int DocumentId { get; set; }
        public SupervisionDocument Document { get; set; } = null!;

        public SupervisionVisitType VisitType { get; set; }
        /// <summary>موعد الخروج</summary>
        public DateTime PlannedAt { get; set; }
        /// <summary>تاريخ ووقت الزيارة الفعلي</summary>
        public DateTime? VisitedAt { get; set; }
        /// <summary>متى أُدخلت نتائجها أول مرة، ومن أدخلها — null = لم تُدخل بعد</summary>
        public DateTime? EnteredAt { get; set; }
        public int? EnteredByUserId { get; set; }
        public User? EnteredBy { get; set; }

        /// <summary>ممثل الجهة المنفذة (المقاول)</summary>
        public string? ContractorRepresentative { get; set; }
        public string? SiteEngineer { get; set; }
        /// <summary>الأعمال الجاري تنفيذها ومواقعها</summary>
        public string? WorksInProgress { get; set; }
        /// <summary>نسبة الإنجاز التقديرية بحجم العمل (نسبة المدة تُحسب)</summary>
        public decimal? WorkProgressPercent { get; set; }
        /// <summary>توصيات كادر الإشراف والقرارات المطلوبة</summary>
        public string? Recommendations { get; set; }
        /// <summary>جهة الإحالة أو التنسيق</summary>
        public string? ReferredTo { get; set; }
        /// <summary>موعد الزيارة التالية</summary>
        public DateTime? NextVisitDate { get; set; }
        /// <summary>المراجع التي تحقّق منها تقرير لجنة الجودة</summary>
        public SupervisionCheckedReferences CheckedReferences { get; set; }

        /// <summary>التذكير بإدخال النتائج بعد مهلة الإعدادات (يُمسح إن تغيّر الموعد)</summary>
        public DateTime? EntryReminderAt { get; set; }
        /// <summary>التذكير بحلول موعد الزيارة التالية (يُمسح إن تغيّر)</summary>
        public DateTime? NextVisitReminderAt { get; set; }

        public List<SupervisionVisitCheck> Checks { get; set; } = [];
    }
}
