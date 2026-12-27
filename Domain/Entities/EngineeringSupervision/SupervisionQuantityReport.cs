namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>
    /// محضر حصر ومطابقة الكميات (P_04)، مرحلي أو نهائي. بنوده اختيارية (استيراد Excel)؛ حين توجد تُحسب منها نسبة الإنجاز
    /// وقيمة المنفَّذ عند الأرشفة، وحين لا توجد تُكتب النسبة كما وردت.
    /// </summary>
    public class SupervisionQuantityReport
    {
        /// <summary>رقم الوثيقة نفسه</summary>
        public int DocumentId { get; set; }
        public SupervisionDocument Document { get; set; } = null!;

        /// <summary>رقم التقرير المرحلي كما في الورقة</summary>
        public int? StageNumber { get; set; }
        public bool IsFinal { get; set; }
        /// <summary>كمياته تراكمية من بداية العقد، لا كميات الفترة وحدها (النموذج لا يذكر أيهما)</summary>
        public bool IsCumulative { get; set; }
        public DateTime PeriodFrom { get; set; }
        public DateTime PeriodTo { get; set; }
        /// <summary>نسبة الإنجاز المكتوبة في الورقة</summary>
        public decimal? ProgressPercent { get; set; }

        /// <summary>
        /// نسبة الإنجاز وقيمة المنفَّذ التراكميتان بعد هذا المحضر، من بنوده وأسعار العقد: تُكتبان عند الأرشفة، ويُعاد حسابهما
        /// لما بعده إن أُرشف محضر أقدم منه أو أُعيد إلى مسودة. محفوظتان لأن القوائم والتنبيه الدوري تقرآنهما لكل العقود.
        /// </summary>
        public decimal? MeasuredPercent { get; set; }
        public decimal? ExecutedValue { get; set; }

        public List<SupervisionQuantityLine> Lines { get; set; } = [];
    }
}
