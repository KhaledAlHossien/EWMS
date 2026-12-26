using Domain.Entities.Identity;
using Domain.Entities.Organization;
using Domain.Enums.CentralStudiesBranch;

namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>
    /// مرحلة المشروع: متتالية (لا تُغلق مرحلة قبل ما قبلها). نسبة تقدمها = متوسط مهامها الموزون.
    /// لا أنواع مراحل ثابتة (قرار المستخدم 2026-12-01: المشاريع لا تتشابه): يُنشأ المشروع بمراحل مستنداته فقط،
    /// ومراحل العمل يضيفها من يدير خطة المشروع باسم يكتبه (StudyRules.CanManagePlan).
    /// </summary>
    public class ProjectStage
    {
        public int Id { get; set; }

        public int ProjectId { get; set; }
        public StudyProject Project { get; set; } = null!;

        /// <summary>اسم المرحلة: فريد في المشروع؛ لمرحلة المستند اسم المستند الثابت</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>المستند الذي تمثّله المرحلة (None = مرحلة عمل)</summary>
        public StudyLinkedDocument LinkedDocument { get; set; }

        /// <summary>مرحلة من خطوة ضبط الجودة: يضيفها ويديرها قسم ضبط الجودة وحده، وتبقى بعد مراحل العمل</summary>
        public bool IsQualityControl { get; set; }

        /// <summary>
        /// مرحلة «تقرير ضبط الجودة» الإلزامية (2026-12-10): تُنشأ تلقائياً عند الإحالة إلى الجودة (ويُعاد فتحها في كل إحالة جديدة)،
        /// ومعها مهمة رفع التقرير. لا تُحذف ولا يتغير اسمها؛ يضيف قسم الجودة ما شاء من مراحل غيرها
        /// </summary>
        public bool IsQualityReport { get; set; }

        public bool IsDocumentStage => LinkedDocument != StudyLinkedDocument.None;

        /// <summary>
        /// إصدار المشروع الذي تُحسب فيه المرحلة (2026-12-26): إصداره عند إضافتها، وإعادة فتحها في إصدار لاحق تنقلها إليه.
        /// سقف الأوزان ونسبة الإنجاز والإحالة إلى الجودة من مراحل الإصدار الحالي وحدها (StudyRules.InCurrentVersion)
        /// </summary>
        public int ProjectVersion { get; set; } = 1;

        public int? ResponsibleDepartmentId { get; set; }
        public Department? ResponsibleDepartment { get; set; }

        public int? ClosedByUserId { get; set; }
        public User? ClosedBy { get; set; }

        public int SortOrder { get; set; }
        public decimal Weight { get; set; }

        public DateTime? PlannedStartDate { get; set; }
        public DateTime? PlannedEndDate { get; set; }
        public DateTime? ActualStartDate { get; set; }
        public DateTime? ActualEndDate { get; set; }

        public StudyStageStatus Status { get; set; }
        public DateTime? ClosedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];

        public List<StageTask> Tasks { get; set; } = [];
    }
}
