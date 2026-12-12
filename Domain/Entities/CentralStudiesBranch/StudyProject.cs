namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>
    /// المشروع — واحد لكل طلب دراسة (RequestId فريد)، محور المرحلة التنفيذية. نسبة التقدم تُحسب من المراحل ولا تُخزَّن.
    /// يُنشأ من أمر بدء معتمد في المسارين. بعد مراحل العمل: ضبط الجودة ← مخطط التنفيذ الزمني ← الطباعة والأرشفة ← تسليم المشروع،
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

        public int ManagerUserId { get; set; }
        public User Manager { get; set; } = null!;

        /// <summary>
        /// مدير المشروع من الجهة الخارجية (استشاري أو مندوب الجهة المستفيدة، ليس موظفاً في النظام) — اسم وجهة نصيان اختياريان
        /// للعرض والطباعة فقط (2026-12-12)؛ يُنسخ من أمر البدء عند الإنشاء ثم يستقل عنه: لا يمنحان رؤية ولا صلاحية ولا يتلقيان إشعارات؛ المدير المسؤول في النظام يبقى ManagerUserId.
        /// </summary>
        public string? ExternalManagerName { get; set; }
        public string? ExternalManagerParty { get; set; }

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

        /// <summary>خطوة ضبط الجودة الإلزامية (StudyQualityPhase): تحدد من يدير المراحل الآن، ثم مخطط التنفيذ الزمني (4) والطباعة والأرشفة (5)</summary>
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
        /// <summary>تأكيد رفع مخطط التنفيذ الزمني (الخطوة ScheduleUploaded): من أكّده ومتى — آخر تأكيد</summary>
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

        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];

        public List<ProjectDepartment> Departments { get; set; } = [];
        public List<ProjectStage> Stages { get; set; } = [];
        public List<StudyScheduleFile> ScheduleFiles { get; set; } = [];
        public List<StudyQualityReport> QualityReports { get; set; } = [];
    }

    /// <summary>
    /// تقرير ضبط الجودة (PDF) لجولة من جولات الجودة (2026-12-10، طلب المستخدم): يرفعه المكلَّف بمهمة «رفع تقرير ضبط الجودة»
    /// في المرحلة الإلزامية، فتكتمل المهمة. سطر لكل جولة (ReferredAt = QualityReferredAt لحظة الرفع)، والاستبدال في الجولة نفسها
    /// يحدّث سطرها؛ تقارير الجولات السابقة تبقى سجلاً. المحتوى في مجلد المرفقات (studies/projects/{id}) كملفات مخطط التنفيذ.
    /// </summary>
    public class StudyQualityReport
    {
        public int Id { get; set; }

        public int ProjectId { get; set; }
        public StudyProject Project { get; set; } = null!;

        /// <summary>الجولة: لحظة إحالة المشروع إلى ضبط الجودة التي رُفع فيها التقرير</summary>
        public DateTime ReferredAt { get; set; }

        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public long Size { get; set; }
        public string StorageKey { get; set; } = string.Empty;

        public int UploadedByUserId { get; set; }
        public User UploadedBy { get; set; } = null!;
        public DateTime UploadedAt { get; set; }
    }

    /// <summary>
    /// ملف من مخطط التنفيذ الزمني للمشروع: واحد لكل نوع (PDF، XML) — الاستبدال يحدّث السطر نفسه، والملف القديم يحذفه
    /// منظّف المجلد (لا يشير إليه سطر). المحتوى في مجلد المرفقات (studies/projects/{id}) كمرفقات الدراسات، أيّاً كان FileStorage:Mode.
    /// </summary>
    public class StudyScheduleFile
    {
        public int Id { get; set; }

        public int ProjectId { get; set; }
        public StudyProject Project { get; set; } = null!;

        public StudyScheduleFileKind Kind { get; set; }

        public string FileName { get; set; } = string.Empty;
        /// <summary>يُكشف من محتوى الملف لا من امتداده</summary>
        public string ContentType { get; set; } = string.Empty;
        public long Size { get; set; }
        public string StorageKey { get; set; } = string.Empty;

        public int UploadedByUserId { get; set; }
        public User UploadedBy { get; set; } = null!;
        public DateTime UploadedAt { get; set; }
    }

    /// <summary>قسم مشارك في المشروع — تضيفه إدارة المشاريع (القسم مرة واحدة لكل مشروع)</summary>
    public class ProjectDepartment
    {
        public int Id { get; set; }

        public int ProjectId { get; set; }
        public StudyProject Project { get; set; } = null!;

        public int DepartmentId { get; set; }
        public Department Department { get; set; } = null!;

        public int AddedByUserId { get; set; }
        public User AddedBy { get; set; } = null!;
        public DateTime AddedAt { get; set; }

        public List<ProjectMember> Members { get; set; } = [];
    }

    /// <summary>عضو فريق المشروع — يعيّنه رئيس القسم المشارك من موظفي قسمه</summary>
    public class ProjectMember
    {
        public int ProjectDepartmentId { get; set; }
        public ProjectDepartment ProjectDepartment { get; set; } = null!;

        public int UserId { get; set; }
        public User User { get; set; } = null!;

        public string? RoleTitle { get; set; }

        public int AssignedByUserId { get; set; }
        public User AssignedBy { get; set; } = null!;
        public DateTime AssignedAt { get; set; }
    }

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

    /// <summary>
    /// مهمة داخل مرحلة — منفصلة عن لوحة مهام EWMS وبنفس آلية الإسناد: عمود إسناد واحد فقط مملوء حسب TargetType (قيد CHECK).
    /// </summary>
    public class StageTask
    {
        public int Id { get; set; }

        public int StageId { get; set; }
        public ProjectStage Stage { get; set; } = null!;

        public StudyTaskTarget TargetType { get; set; }

        public int? DepartmentId { get; set; }
        public Department? Department { get; set; }

        public int? OfficeId { get; set; }
        public Office? Office { get; set; }

        public int? AssigneeUserId { get; set; }
        public User? Assignee { get; set; }

        public int AssignedByUserId { get; set; }
        public User AssignedBy { get; set; } = null!;

        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }

        public DateTime? PlannedStartDate { get; set; }
        public DateTime? PlannedEndDate { get; set; }
        public DateTime? ActualStartDate { get; set; }
        public DateTime? ActualEndDate { get; set; }

        /// <summary>نسبة الإنجاز 0–100</summary>
        public decimal Progress { get; set; }
        /// <summary>وزن المهمة داخل مرحلتها</summary>
        public decimal Weight { get; set; }
        public StudyTaskStatus Status { get; set; }

        /// <summary>مهمة «رفع تقرير ضبط الجودة» في المرحلة الإلزامية: تكتمل برفع التقرير PDF فقط، ولا تُحذف ولا يتغير عنوانها</summary>
        public bool IsQualityReport { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];
    }
}
