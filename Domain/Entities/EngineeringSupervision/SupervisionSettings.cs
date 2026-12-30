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
        /// <summary>كم يوماً بعد المباشرة يُنتظر أن يبدأ المقاول العمل، ويُنبَّه إن لم يظهر ذلك في زيارة أو حصر</summary>
        public int ContractorStartDays { get; set; }
        /// <summary>التنبيهان قبل انتهاء الكفالة: الأول أبعد من الثاني</summary>
        public int GuaranteeFirstAlertDays { get; set; }
        public int GuaranteeSecondAlertDays { get; set; }

        // التعاقد: ما تبدأ به كل عملية جديدة (وما أُعلن لا يتغير بتغييرها)
        /// <summary>أقل مدة إعلان بالأيام؛ الأقصر منها بقرار معلل</summary>
        public int MinAnnouncementDays { get; set; }
        /// <summary>التزام العارض بعرضه بعد انتهاء التقديم</summary>
        public int OfferValidityDays { get; set; }
        public decimal DocsPassScore { get; set; }
        public decimal TechnicalPassScore { get; set; }
        /// <summary>وزن العلامة الفنية في المسار متعدد المراحل، والباقي للمالية</summary>
        public decimal TechnicalWeightPercent { get; set; }
        /// <summary>مهلة الاعتراض بين النتائج الفنية وفتح المالي؛ 0 = بلا مهلة</summary>
        public int ObjectionDays { get; set; }
        /// <summary>مدة عمل لجنتي الفض منذ قرار تشكيلهما</summary>
        public int CommitteeValidityMonths { get; set; }
        /// <summary>مهلة إنجاز كل خطوة في التعاقد بالأيام؛ ما زاد عليها يظهر متعثراً في لوحة التعاقد</summary>
        public int StepTargetDays { get; set; }

        public int? UpdatedByUserId { get; set; }
        public User? UpdatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];
    }
}
