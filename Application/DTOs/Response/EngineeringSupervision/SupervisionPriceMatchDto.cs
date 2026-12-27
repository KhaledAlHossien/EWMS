namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>
    /// مطابقة الأعمال المنفذة بالكشوف: رأس الوثيقة ومراجعها وخلاصتها المالية وبنودها. المسودة بالكميات المعتمدة والأسعار كما هي
    /// الآن، وتُجمَّد عند إرسالها للتوقيع
    /// </summary>
    public class SupervisionPriceMatchDto : ISupervisionDocumentDetailDto
    {
        public SupervisionDocumentDto Document { get; set; } = new();

        /// <summary>تقرير الكميات المعتمد: حصر فعلي (42) أو محضر حصر (5)</summary>
        public int QuantityReportId { get; set; }
        public int QuantityReportKind { get; set; }
        public string QuantityReportKindName { get; set; } = string.Empty;
        /// <summary>رقم ورقته وإلا رقم النظام</summary>
        public string QuantityReportNumber { get; set; } = string.Empty;
        public DateTime QuantityReportDate { get; set; }
        /// <summary>آخر يوم في فترته (القياس الميداني)</summary>
        public DateTime MeasuredTo { get; set; }
        public bool QuantityReportArchived { get; set; }

        /// <summary>كتاب انتهاء أعمال العقد (رقم ورقته وإلا رقم النظام)</summary>
        public string? EndOfWorksNumber { get; set; }
        public DateTime? EndOfWorksDate { get; set; }
        public int StatementsCount { get; set; }
        public string? FinalStatementNumber { get; set; }
        public DateTime? FinalStatementDate { get; set; }

        public int LinesCount { get; set; }
        /// <summary>بنود اختلفت كميتها في الكشوف عن المعتمدة</summary>
        public int DifferencesCount { get; set; }
        /// <summary>إجمالي تكاليف المشروع: الكميات المعتمدة بأسعار العقد</summary>
        public decimal ApprovedTotal { get; set; }
        /// <summary>كميات الكشوف بأسعار العقد</summary>
        public decimal StatementsTotal { get; set; }
        /// <summary>المتوجب حسمه من المقاول (كشوفه أكثر من المعتمد)، والمتوجب إضافته له</summary>
        public decimal ToDeduct { get; set; }
        public decimal ToAdd { get; set; }
        /// <summary>صافي التعديل = الإضافة − الحسم (السالب حسم)</summary>
        public decimal Net { get; set; }
        public int Currency { get; set; }
        public string CurrencyName { get; set; } = string.Empty;

        /// <summary>في التفاصيل فقط</summary>
        public List<SupervisionPriceMatchLineDto> Lines { get; set; } = [];
    }
}
