using Domain.Entities.DeviceInventory;
using Domain.Entities.Identity;
using Domain.Entities.Organization;
using Domain.Enums.CentralStudiesBranch;

namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>
    /// المشروع — واحد لكل طلب دراسة (RequestId فريد)، محور المرحلة التنفيذية. نسبة التقدم تُحسب من المراحل ولا تُخزَّن.
    /// يُنشأ من أمر بدء معتمد في المسارين. بعد مراحل العمل: ضبط الجودة ← الجدول الزمني لتنفيذ المشروع ← الطباعة والأرشفة ← تسليم المشروع،
    /// يوقّعه في المركزية إدارة المشاريع ثم رئيس الفرع، وفي الفرع الجغرافي التنسيق والارتباط ثم إدارة المشاريع ثم رئيس الفرع؛ التوقيع الأخير يكمله.
    /// </summary>
    public class StudyProject
    {
        public int Id { get; set; }

        /// <summary>طلب الدراسة جذر السلسلة (منه فرع الدراسة ومساره)</summary>
        public int RequestId { get; set; }
        public StudyRequest Request { get; set; } = null!;

        /// <summary>أمر البدء — مسار المركزية فقط</summary>
        public int? StartOrderId { get; set; }
        public StudyStartOrder? StartOrder { get; set; }

        public int BranchId { get; set; }
        public Branch Branch { get; set; } = null!;

        /// <summary>
        /// موقع المشروع في سجل المواقع المشترك — منسوخ من طلب الدراسة عند إنشاء المشروع (موقع الطلب لا يتغير بعد اعتماده)
        /// ليقرأه مزوّد الخريطة بلا المرور بسلسلة الطلب ← التكليف ← الرد ← أمر البدء. قد يكون فارغاً (طلب بلا موقع).
        /// </summary>
        public int? SiteId { get; set; }
        public Site? Site { get; set; }

        /// <summary>
        /// مدير المشروع واحد من اثنين بالضبط (2026-12-12، قيد CHECK؛ يُنسخ من أمر البدء عند الإنشاء): موظف في النظام (ManagerUserId) أو اسم من خارج النظام
        /// (ExternalManagerName: استشاري أو مندوب الجهة المستفيدة بلا حساب). المدير من خارج النظام لا يرى ولا يُشعَر بشيء بصفته مديراً.
        /// </summary>
        public int? ManagerUserId { get; set; }
        public User? Manager { get; set; }
        public string? ExternalManagerName { get; set; }

        public int CreatedByUserId { get; set; }
        public User CreatedBy { get; set; } = null!;

        /// <summary>كود المشروع (منسوخ من التكليف عند الإنشاء)</summary>
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;

        public DateTime PlannedStartDate { get; set; }
        public DateTime PlannedEndDate { get; set; }
        public DateTime? ActualStartDate { get; set; }
        public DateTime? ActualEndDate { get; set; }

        public StudyProjectStatus Status { get; set; }

        /// <summary>خطوة ضبط الجودة الإلزامية (StudyQualityPhase): تحدد من يدير المراحل الآن، ثم الجدول الزمني لتنفيذ المشروع (4) والطباعة والأرشفة (5)</summary>
        public StudyQualityPhase QualityPhase { get; set; }
        /// <summary>آخر إحالة إلى ضبط الجودة</summary>
        public DateTime? QualityReferredAt { get; set; }
        /// <summary>آخر إعادة من ضبط الجودة إلى الأقسام وسببها (السجل يحفظ كل الإعادات)</summary>
        public DateTime? QualityReturnedAt { get; set; }
        public string? QualityReturnReason { get; set; }
        /// <summary>اعتماد خطوة الجودة: من اعتمدها ومتى ونسخة توقيعه الحالية لحظتها (لا تتغير بإعادة الطباعة)</summary>
        public int? QualityApprovedByUserId { get; set; }
        public User? QualityApprovedBy { get; set; }
        public DateTime? QualityApprovedAt { get; set; }
        public int? QualitySignatureId { get; set; }
        public UserSignature? QualitySignature { get; set; }
        /// <summary>
        /// توقيع رئيس الفرع على اعتماد ضبط الجودة (2026-12-12): بعد اعتماد الجودة يبقى المشروع في الخطوة 2 (QualityApprovedAt مضبوط)
        /// حتى يوقّع رئيس الفرع فينتقل إلى 3؛ ورفضه يعيده إلى الجودة (يُمسح اعتمادها) بسببه. التوقيع نفسه في StudyApprovals.
        /// </summary>
        public DateTime? QualityBranchHeadApprovedAt { get; set; }
        public DateTime? QualityBranchHeadReturnedAt { get; set; }
        public string? QualityBranchHeadReturnReason { get; set; }
        /// <summary>تأكيد رفع الجدول الزمني لتنفيذ المشروع (الخطوة ScheduleUploaded): من أكّده ومتى — آخر تأكيد</summary>
        public int? ScheduleSubmittedByUserId { get; set; }
        public User? ScheduleSubmittedBy { get; set; }
        public DateTime? ScheduleSubmittedAt { get; set; }
        /// <summary>
        /// موافقة إدارة التصميم على المخطط بعد تأكيده (2026-12-10): من وافق ومتى ونسخة توقيعه لحظتها. في الخطوة 4 بلا موافقة = بانتظار
        /// إدارة التصميم، ومعها = بانتظار الطباعة والأرشفة. يُمسح بكل تأكيد جديد للمخطط.
        /// </summary>
        public int? ScheduleApprovedByUserId { get; set; }
        public User? ScheduleApprovedBy { get; set; }
        public DateTime? ScheduleApprovedAt { get; set; }
        public int? ScheduleSignatureId { get; set; }
        public UserSignature? ScheduleSignature { get; set; }
        /// <summary>آخر إعادة للمخطط من إدارة التصميم إلى التخطيط وسببها (السجل يحفظ كل الإعادات)</summary>
        public DateTime? ScheduleReturnedAt { get; set; }
        public string? ScheduleReturnReason { get; set; }
        /// <summary>تأكيد طباعة المخططات وأرشفتها (الخطوة Archived): من أكّده ومتى — آخر تأكيد (2026-12-05)</summary>
        public int? ArchivedByUserId { get; set; }
        public User? ArchivedBy { get; set; }
        public DateTime? ArchivedAt { get; set; }
        /// <summary>
        /// تأكيد تسليم المشروع (2026-12-10): تأكيد واحد من الديوان أو التنسيق والارتباط (ConfirmStudyProjectHandover) بعد الطباعة والأرشفة،
        /// فيكتمل المشروع. المشاريع التي سُلّمت بالتواقيع قبلها بلا قيمة (تواقيعها في StudyApprovals.ProjectId)
        /// </summary>
        public int? HandedOverByUserId { get; set; }
        public User? HandedOverBy { get; set; }
        public DateTime? HandedOverAt { get; set; }

        /// <summary>
        /// الإصدار (2026-12-20): 1 عند الإنشاء، ويزيد بإعادة فتح المشروع المسلَّم (StudyProjectRevision). في الإصدار 2 وما بعده يكتمل
        /// المشروع بتوقيع رئيس الفرع على اعتماد ضبط الجودة
        /// </summary>
        public int Version { get; set; } = 1;

        /// <summary>إشعارا اقتراب النهاية المخططة (قبل 14 يوماً ثم 3 أيام)، مرة لكل تاريخ نهاية (يُمسحان إن تغيّر)</summary>
        public DateTime? EndIn14NotifiedAt { get; set; }
        public DateTime? EndIn3NotifiedAt { get; set; }
        /// <summary>إشعار رئيس الفرع ببلوغ الإنجاز 80%، مرة واحدة</summary>
        public DateTime? Progress80NotifiedAt { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];

        public List<ProjectDepartment> Departments { get; set; } = [];
        public List<ProjectStage> Stages { get; set; } = [];
        public List<StudyScheduleFile> ScheduleFiles { get; set; } = [];
        public List<StudyQualityReport> QualityReports { get; set; } = [];
        public List<StudyProjectRevision> Revisions { get; set; } = [];
        public List<StudyEndDateChange> EndDateChanges { get; set; } = [];
    }
}
