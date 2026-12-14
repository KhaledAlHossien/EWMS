namespace Application.DTOs.Request.CentralStudies
{
    /// <summary>طلب تجهيز دراسة تكاليف</summary>
    public class StudyRequestFormDto
    {
        /// <summary>رقم الطلب الوارد من الديوان المركزي — إدخال يدوي إلزامي ما لم يكن الطلب شفهياً</summary>
        public string RequestNumber { get; set; } = string.Empty;
        /// <summary>طلب شفهي: يُتجاهل RequestNumber ويُحفظ XXX (ويدخل في كود المشروع) إلى أن يُسجَّل الرقم الرسمي</summary>
        public bool IsVerbal { get; set; }
        public DateTime RequestDate { get; set; }
        /// <summary>1 مستعجل، 2 عادي</summary>
        public int Urgency { get; set; }
        /// <summary>حقل قديم محفوظ للتوافق؛ رقم الطلب المعتمد هو RequestNumber</summary>
        public string? DiwanRequestNumber { get; set; }
        public string? MinistryArchiveNumber { get; set; }
        public DateTime? MinistryArchiveDate { get; set; }
        public string? AdminArchiveNumber { get; set; }
        public DateTime? AdminArchiveDate { get; set; }
        public string? BeneficiaryArchiveNumber { get; set; }
        public DateTime? AddedDate { get; set; }
        public string? EntityCode { get; set; }
        public int? MainBeneficiaryId { get; set; }
        /// <summary>للتوافق مع عرض المستند؛ الخادم يأخذ الاسم من الجهة المختارة</summary>
        public string MainBeneficiary { get; set; } = string.Empty;
        /// <summary>الجهة الفرعية من StudyLookups/SubBeneficiaries، تتبع MainBeneficiaryId (اختيارية)</summary>
        public int? SubBeneficiaryId { get; set; }
        /// <summary>للتوافق فقط: الخادم يأخذ الاسم من الجهة الفرعية المختارة (نص قديم بلا جهة يبقى إن أُعيد كما هو)</summary>
        public string? SubBeneficiary { get; set; }
        /// <summary>رمز المحافظة SY01…SY14</summary>
        public string GovernorateCode { get; set; } = string.Empty;
        public string? Area { get; set; }
        public string? CityOrVillage { get; set; }
        public string? PropertyNature { get; set; }
        /// <summary>1 إنشاء، 2 صيانة وترميم، 3 إنشاء جديد / صيانة وترميم</summary>
        public int WorkType { get; set; }
        public string? FollowerName { get; set; }
        /// <summary>رقم المتابع: نص حر يقبل الأحرف والأرقام والرموز، حتى 50 حرفاً</summary>
        public string? FollowerPhone { get; set; }
        public string? Notes { get; set; }
        /// <summary>اختياري: الموقع من سجل المواقع المشترك</summary>
        public int? SiteId { get; set; }
        /// <summary>
        /// فرع الدراسة (StudyLookups/StudyBranches): المركزية أو فرع جغرافي — يحدد مسار الدراسة، ومنه فرع الطلب في النظام.
        /// يتغير في المسودة فقط.
        /// </summary>
        public int StudyBranchId { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
