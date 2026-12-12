namespace Application.DTOs.Response
{
    // ════════════════════ فرع الدراسات المركزية: المخرجات ════════════════════
    // كل تعداد يأتي رقماً مع اسمه العربي (…Name). أعلام Can… محسوبة لصلاحيات المستخدم الحالي وحالة السجل.

    public class StudyLookupDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Code { get; set; }
        public bool IsActive { get; set; }
    }

    /// <summary>جهة فرعية مع جهتها الرئيسية</summary>
    public class StudySubBeneficiaryDto
    {
        public int Id { get; set; }
        public int MainBeneficiaryId { get; set; }
        public string MainBeneficiaryName { get; set; } = string.Empty;
        public string? MainBeneficiaryCode { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        /// <summary>مختارة في طلبات: لا تُحذف ولا تنتقل إلى جهة رئيسية أخرى (تُعطَّل)</summary>
        public bool InUse { get; set; }
    }

    /// <summary>فرع دراسة: المركزية أو فرع جغرافي، تحت فرع الدراسات في النظام</summary>
    public class StudyBranchDto
    {
        public int Id { get; set; }
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public int Code { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Track { get; set; }
        public string TrackName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        /// <summary>له طلبات: لا يتغير رمزه ولا مساره ولا يُحذف (يُعطَّل)</summary>
        public bool InUse { get; set; }
        public byte[] RowVersion { get; set; } = [];
    }

    /// <summary>قيمة تعداد واسمها (لقوائم الواجهة)</summary>
    public record StudyEnumValueDto(int Value, string Name);

    /// <summary>
    /// موظف في قوائم اختيار فرع الدراسات (مدير المشروع، المهندسون، أعضاء الفريق) — موظف نشط من فرع الدراسة،
    /// بلا بريد ولا هاتف ولا رقم ذاتي ولا دور.
    /// </summary>
    public class StudyEmployeeDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public int? DepartmentId { get; set; }
        public string? DepartmentName { get; set; }
        public int? OfficeId { get; set; }
        public string? OfficeName { get; set; }
    }

    /// <summary>مكتب من مكاتب قسم مشارك (هدف «مكتب» في مهمة المرحلة)</summary>
    public record StudyOfficeOptionDto(int Id, string Name);

    /// <summary>سلسلة الدراسة من الطلب إلى المشروع — للتنقل بين المستندات</summary>
    public class StudyChainDto
    {
        public int RequestId { get; set; }
        public string RequestNumber { get; set; } = string.Empty;
        public int RequestStatus { get; set; }
        /// <summary>فرع الدراسة ومساره: 1 السلسلة الكاملة، 2 تنسيق (السلسلة نفسها يملؤها التنسيق والارتباط عن الفرع الجغرافي)</summary>
        public int StudyBranchId { get; set; }
        public string StudyBranchName { get; set; } = string.Empty;
        public int Track { get; set; }
        public int? AssignmentId { get; set; }
        public string? AssignmentNumber { get; set; }
        public int? AssignmentStatus { get; set; }
        public int? ResponseId { get; set; }
        public int? ResponseStatus { get; set; }
        /// <summary>معاملة الديوان (خطوة ثابتة بعد الرد): فارغة ما لم تُنشأ</summary>
        public int? DiwanId { get; set; }
        public string? DiwanNumber { get; set; }
        public int? DiwanStatus { get; set; }
        /// <summary>مرحلة معاملة الديوان (StudyDiwanStage): 1 لدى الديوان … 5 رفض مركزي بانتظار مدير المشاريع … 8 جاهزة لصادر جديد</summary>
        public int? DiwanStage { get; set; }
        /// <summary>قرار الديوان المركزي كما حدده رئيس الفرع: 1 موافقة، 2 رفض (فارغ قبل الإحالة)</summary>
        public int? CentralDecision { get; set; }
        public int? StartOrderId { get; set; }
        public string? StartOrderNumber { get; set; }
        public int? StartOrderStatus { get; set; }
        public int? ProjectId { get; set; }
        public string? ProjectCode { get; set; }
        public int? ProjectStatus { get; set; }
        /// <summary>
        /// خطوة المشروع بعد عمل الأقسام (StudyQualityPhase: 1 عمل الأقسام، 2 عند ضبط الجودة، 3 اعتمده، 4 رُفع مخطط التنفيذ الزمني،
        /// 5 طُبعت المخططات وأُرشفت) — فارغة بلا مشروع. لعقد «ضبط الجودة» و«مخطط التنفيذ الزمني» و«الطباعة والأرشفة» و«تسليم المشروع»
        /// (5 مع ProjectStatus مكتمل = سُلِّم) بعد المشروع في خط الخطوات بكل صفحات السلسلة.
        /// </summary>
        public int? ProjectQualityPhase { get; set; }
        /// <summary>أعاده ضبط الجودة إلى الأقسام ولم يُحَل بعد (الخطوة 1 وآخر إعادة بعد آخر إحالة — لا رفض التسليم)</summary>
        public bool ProjectQualityReturned { get; set; }
        /// <summary>اكتملت تواقيع مخطط التنفيذ الزمني (الخطوة 4 بلا اكتمالها = قيد التوقيع)</summary>
        public bool ProjectScheduleApproved { get; set; }
        /// <summary>اعتمده ضبط الجودة وينتظر توقيع رئيس الفرع (الخطوة 2 — 2026-12-12)</summary>
        public bool ProjectQualityAwaitingBranchHead { get; set; }
    }

    /// <summary>سطر توقيع على مستند</summary>
    public class StudyApprovalDto
    {
        public int Id { get; set; }
        public int SignerRole { get; set; }
        public string SignerRoleName { get; set; } = string.Empty;
        public int SortOrder { get; set; }
        public int Decision { get; set; }
        public string DecisionName { get; set; } = string.Empty;
        public int? SignerUserId { get; set; }
        public string? SignerName { get; set; }
        public string? JobTitle { get; set; }
        public bool HasSignature { get; set; }
        public DateTime? DecidedAt { get; set; }
        public string? Note { get; set; }
        /// <summary>المستخدم الحالي يستطيع التوقيع على هذا السطر الآن</summary>
        public bool CanDecide { get; set; }
        /// <summary>
        /// ما يمنع الاعتماد على هذا السطر الآن، والرفض يبقى متاحاً (null = لا مانع). يُملأ لسطر يستطيع المستخدم توقيعه فقط،
        /// اليوم في إشعار الرد: جزء الموقّع ناقص (StudyResponseParts)
        /// </summary>
        public string? BlockedReason { get; set; }
    }

    /// <summary>سطر في «بانتظار توقيعي»</summary>
    public class StudyApprovalQueueItemDto
    {
        public int ApprovalId { get; set; }
        public int OwnerType { get; set; }
        public string OwnerTypeName { get; set; } = string.Empty;
        public int OwnerId { get; set; }
        public string OwnerNumber { get; set; } = string.Empty;
        public string OwnerTitle { get; set; } = string.Empty;
        public int SignerRole { get; set; }
        public string SignerRoleName { get; set; } = string.Empty;
        public int SortOrder { get; set; }
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
    }

    /// <summary>أعلام الإجراءات المشتركة للمستندات</summary>
    public abstract class StudyDocumentDtoBase
    {
        public int Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public int CreatedByUserId { get; set; }
        public string CreatedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];

        public bool CanEdit { get; set; }
        public bool CanDelete { get; set; }
        /// <summary>يُرسل للاعتماد (أو يُسجَّل نهائياً للطلب)</summary>
        public bool CanSubmit { get; set; }
        public bool CanCancel { get; set; }

        /// <summary>في التفاصيل فقط</summary>
        public StudyChainDto? Chain { get; set; }
        public List<StudyApprovalDto> Approvals { get; set; } = [];

        /// <summary>
        /// من يوقّع الآن (المستند بانتظار الاعتماد): حاملو صلاحية الصفة التالية ضمن حدّها، بلا المدير العام. null = لا ينطبق.
        /// قائمة فارغة = لا أحد يملك الصلاحية فيتعثّر المستند.
        /// </summary>
        public List<StudyPersonDto>? NextSigners { get; set; }
        /// <summary>العدد الكلي لمن يوقّع الآن (القائمة مقصوصة)</summary>
        public int NextSignersTotal { get; set; }
        /// <summary>من يصدر المستند التالي (المستند معتمد ولم يصدر التالي): حاملو صلاحية إصداره ضمن حدّها، بلا المدير العام. null = لا ينطبق</summary>
        public List<StudyPersonDto>? NextIssuers { get; set; }
        /// <summary>العدد الكلي لمن يصدر التالي (القائمة مقصوصة)</summary>
        public int NextIssuersTotal { get; set; }
    }

    /// <summary>موظف في «من يوقّع أو يصدر التالي»: الاسم والقسم والمسمّى فقط</summary>
    public class StudyPersonDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        /// <summary>رقم القسم (لتصفية القوائم بالرقم لا بالاسم، مثل أقسام التنسيق والارتباط)</summary>
        public int? DepartmentId { get; set; }
        public string? DepartmentName { get; set; }
        public string? JobTitle { get; set; }
    }

    public class StudyRequestDto : StudyDocumentDtoBase
    {
        public int Id { get; set; }
        public string RequestNumber { get; set; } = string.Empty;
        /// <summary>طلب شفهي: RequestNumber = XXX إلى أن يُسجَّل الرقم الرسمي (CanSetOfficialNumber)</summary>
        public bool IsVerbal { get; set; }
        public DateTime RequestDate { get; set; }
        public int Urgency { get; set; }
        public string UrgencyName { get; set; } = string.Empty;
        public string? DiwanRequestNumber { get; set; }
        public string? MinistryArchiveNumber { get; set; }
        public DateTime? MinistryArchiveDate { get; set; }
        public string? AdminArchiveNumber { get; set; }
        public DateTime? AdminArchiveDate { get; set; }
        public string? BeneficiaryArchiveNumber { get; set; }
        public DateTime? AddedDate { get; set; }
        public string? EntityCode { get; set; }
        public int? MainBeneficiaryId { get; set; }
        public string MainBeneficiary { get; set; } = string.Empty;
        /// <summary>null مع اسم = نص قديم أُدخل قبل جدول الجهات الفرعية</summary>
        public int? SubBeneficiaryId { get; set; }
        public string? SubBeneficiary { get; set; }
        public string GovernorateCode { get; set; } = string.Empty;
        public string GovernorateName { get; set; } = string.Empty;
        public string? Area { get; set; }
        public string? CityOrVillage { get; set; }
        public string? PropertyNature { get; set; }
        public int WorkType { get; set; }
        public string WorkTypeName { get; set; } = string.Empty;
        public string? FollowerName { get; set; }
        public string? FollowerPhone { get; set; }
        public string? Notes { get; set; }
        public int? SiteId { get; set; }
        public string? SiteName { get; set; }
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        /// <summary>فرع الدراسة: رمزه أول كود المشروع، ومساره يحدد الخطوة التالية</summary>
        public int StudyBranchId { get; set; }
        public int StudyBranchCode { get; set; }
        public string StudyBranchName { get; set; } = string.Empty;
        public int Track { get; set; }
        public string TrackName { get; set; } = string.Empty;
        /// <summary>يمكن إصدار تكليف له الآن (معتمد وبلا تكليف؛ تكليف طلب الفرع الجغرافي لموظفي التنسيق والارتباط)</summary>
        public bool CanCreateAssignment { get; set; }
        /// <summary>طلب شفهي غير ملغى ولدى المستخدم EditStudyRequest: يسجّل رقمه الرسمي (PUT StudyRequests/OfficialNumber/{id})</summary>
        public bool CanSetOfficialNumber { get; set; }
    }

    public class StudyAssignmentDto : StudyDocumentDtoBase
    {
        public int Id { get; set; }
        public int RequestId { get; set; }
        public string RequestNumber { get; set; } = string.Empty;
        public string MainBeneficiary { get; set; } = string.Empty;
        public string? SubBeneficiary { get; set; }
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public int FollowingDepartmentId { get; set; }
        public string FollowingDepartmentName { get; set; } = string.Empty;
        public string AssignmentNumber { get; set; } = string.Empty;
        public DateTime AssignmentDate { get; set; }
        public string? ProjectCode { get; set; }
        public decimal? AllocatedBudget { get; set; }
        /// <summary>الميزانية المرصودة للجهة المستفيدة (اختيارية) — غير الميزانية المخصصة</summary>
        public decimal? BeneficiaryBudget { get; set; }
        public string ScopeSummary { get; set; } = string.Empty;
        public bool NeedsTechnicalEvaluation { get; set; }
        public bool NeedsResourceEstimate { get; set; }
        public bool NeedsPreliminaryBudget { get; set; }
        public bool NeedsFinalRecommendation { get; set; }
        public DateTime ReferralDate { get; set; }
        public DateTime ResponseDeadline { get; set; }
        public int Priority { get; set; }
        public string PriorityName { get; set; } = string.Empty;
        public bool CanCreateResponse { get; set; }
    }

    public class ResponseBuildingDto
    {
        public int BuildingType { get; set; }
        public string BuildingTypeName { get; set; } = string.Empty;
        /// <summary>عدد أسطر التفاصيل (المباني المختلفة)</summary>
        public int BuildingCount { get; set; }
        /// <summary>مجموع التكرارات: عدد المباني الفعلي مع التكرار</summary>
        public int TotalRepetitions { get; set; }
        /// <summary>المساحة كاملة: مجموع (المساحة × التكرار)</summary>
        public decimal BuildingsArea { get; set; }
        public List<ResponseBuildingDetailDto> Details { get; set; } = [];
    }

    public class ResponseBuildingDetailDto
    {
        public string Code { get; set; } = string.Empty;
        public string Function { get; set; } = string.Empty;
        /// <summary>مساحة المبنى الواحد</summary>
        public decimal Area { get; set; }
        public int Repetitions { get; set; }
        /// <summary>المساحة كاملة = المساحة × التكرار</summary>
        public decimal TotalArea { get; set; }
        public string? Note { get; set; }
    }

    public class ResponseCostItemDto
    {
        public int Id { get; set; }
        public int SortOrder { get; set; }
        public string Description { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public int Repetitions { get; set; }
        /// <summary>الكلفة كاملة = الكمية × سعر الوحدة × التكرار</summary>
        public decimal Total { get; set; }
    }

    public class ResponseStaffDto
    {
        public int DisciplineId { get; set; }
        public string DisciplineName { get; set; } = string.Empty;
        public int StaffCount { get; set; }
    }

    public class StudyItemDto
    {
        public int Id { get; set; }
        public string Item { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public string? Note { get; set; }
    }

    /// <summary>إشعار الرد على التكليف</summary>
    public class StudyResponseDto : StudyDocumentDtoBase
    {
        public int Id { get; set; }
        public int AssignmentId { get; set; }
        public string AssignmentNumber { get; set; } = string.Empty;
        public string? ProjectCode { get; set; }
        public int RequestId { get; set; }
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public int FollowingDepartmentId { get; set; }
        public string FollowingDepartmentName { get; set; } = string.Empty;
        public DateTime ResponseDate { get; set; }
        public int? ProposedManagerUserId { get; set; }
        /// <summary>اسم الموظف، أو الاسم من خارج النظام حين لا موظف</summary>
        public string? ProposedManagerName { get; set; }
        public string? ProposedExternalManagerName { get; set; }
        public int Recommendation { get; set; }
        public string RecommendationName { get; set; } = string.Empty;
        public int? RequiredDays { get; set; }
        /// <summary>المدة اللازمة لإعداد الدراسة بتقدير مكتب التخطيط (أيام)</summary>
        public int? PlanningOfficeDays { get; set; }
        public string ResponseNumber { get; set; } = string.Empty;
        public decimal? SiteArea { get; set; }
        public string? SiteNote { get; set; }
        /// <summary>التكلفة المبدئية المدخلة يدوياً (جزء القسم المتابع)</summary>
        public decimal? InitialCost { get; set; }
        public bool CostsInUsd { get; set; }
        public decimal? UsdToSypRate { get; set; }
        /// <summary>مجموع جدول التكلفة التفصيلي (يُحسب)</summary>
        public decimal TotalCost { get; set; }
        /// <summary>يعدّل جزء القسم المتابع الآن (مسودة أو مرفوض، من قسم التكليف)</summary>
        public bool CanEditFollowingPart { get; set; }
        /// <summary>يعدّل جزء التخطيط الآن (وقع القسم المتابع وجاء دور التخطيط)</summary>
        public bool CanEditPlanningPart { get; set; }
        /// <summary>يضع مدة مكتب التخطيط الآن (نافذة جزء التخطيط نفسها، لحامل SetStudyPlanningOfficeDuration)</summary>
        public bool CanEditPlanningOfficeDays { get; set; }
        /// <summary>الناقص من جزء القسم المتابع قبل إرساله للاعتماد وتوقيعه (فارغة = مكتمل، ودائماً فارغة مع «غير متاح»)</summary>
        public List<string> FollowingPartMissing { get; set; } = [];
        /// <summary>الناقص من جزء التخطيط قبل توقيعه (فارغة = مكتمل، ودائماً فارغة مع «غير متاح»)</summary>
        public List<string> PlanningPartMissing { get; set; } = [];
        public List<ResponseBuildingDto> Buildings { get; set; } = [];
        public List<ResponseCostItemDto> CostItems { get; set; } = [];
        public List<ResponseStaffDto> StaffEstimates { get; set; } = [];
        public List<StudyItemDto> LogisticItems { get; set; } = [];
        /// <summary>الجهة المستفيدة من الطلب</summary>
        public string MainBeneficiary { get; set; } = string.Empty;
        public string? SubBeneficiary { get; set; }
        /// <summary>يُنشئ معاملة الديوان (رد معتمد بلا معاملة ولا أمر بدء)</summary>
        public bool CanCreateDiwanTransaction { get; set; }
        /// <summary>مرحلة معاملة الديوان إن وُجدت (لصفحة الرد: قيد تعديل تخطيطي أو فني بعد رفض مركزي)</summary>
        public int? DiwanStage { get; set; }
        public string? DiwanStageName { get; set; }
        /// <summary>أثناء التعديل التخطيطي أو الفني فقط: سبب التعديل كما كتبه مدير المشاريع</summary>
        public string? DiwanRevisionReason { get; set; }
        /// <summary>أثناء التعديل فقط: سبب الرفض المركزي كما كتبه رئيس الفرع</summary>
        public string? DiwanRejectionNote { get; set; }
    }

    public class StartOrderEngineerDto
    {
        public int EngineerUserId { get; set; }
        public string EngineerName { get; set; } = string.Empty;
        public int DisciplineId { get; set; }
        public string DisciplineName { get; set; } = string.Empty;
    }

    public class StudyStartOrderDto : StudyDocumentDtoBase
    {
        /// <summary>معاملة الديوان التي صدر منها الأمر (الأوامر الأقدم من المعاملات بلا معاملة)</summary>
        public int? DiwanTransactionId { get; set; }
        public string? DiwanTransactionNumber { get; set; }
        public int Id { get; set; }
        public int ResponseId { get; set; }
        public int AssignmentId { get; set; }
        public string AssignmentNumber { get; set; } = string.Empty;
        public string? ProjectCode { get; set; }
        public int RequestId { get; set; }
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public int CompetentDepartmentId { get; set; }
        public string CompetentDepartmentName { get; set; } = string.Empty;
        /// <summary>null حين المدير من خارج النظام؛ ProjectManagerName = اسم الموظف أو الاسم من خارج النظام</summary>
        public int? ProjectManagerUserId { get; set; }
        public string ProjectManagerName { get; set; } = string.Empty;
        public string? ExternalManagerName { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public DateTime OrderDate { get; set; }
        public DateTime StudyStartDate { get; set; }
        public DateTime StudyDeadline { get; set; }
        public List<StartOrderEngineerDto> Engineers { get; set; } = [];
        public List<StudyItemDto> Resources { get; set; } = [];
        public bool CanCreateProject { get; set; }
    }

    public class ProjectMemberDto
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? RoleTitle { get; set; }
        public string AssignedByName { get; set; } = string.Empty;
        public DateTime AssignedAt { get; set; }
    }

    public class ProjectDepartmentDto
    {
        public int Id { get; set; }
        public int DepartmentId { get; set; }
        public string DepartmentName { get; set; } = string.Empty;
        public string AddedByName { get; set; } = string.Empty;
        public DateTime AddedAt { get; set; }
        public List<ProjectMemberDto> Members { get; set; } = [];
        /// <summary>مكاتب القسم (لاختيار هدف «مكتب» في المهمة)</summary>
        public List<StudyOfficeOptionDto> Offices { get; set; } = [];
        /// <summary>المستخدم الحالي يعيّن أعضاء هذا القسم (رئيسه)</summary>
        public bool CanManageMembers { get; set; }
    }

    public class ProjectStageDto
    {
        public int Id { get; set; }
        public int ProjectId { get; set; }
        public string Name { get; set; } = string.Empty;
        /// <summary>
        /// مرحلة المستند (0 = مرحلة عمل): 1 الطلب، 2 التكليف، 3 الرد، 5 معاملة الديوان، 4 أمر البدء — تُنشأ مغلقة مع المشروع،
        /// لا تُعدَّل ولا تُحذف ولا يُعاد فتحها، ولا تدخل في نسبة الإنجاز
        /// </summary>
        public int LinkedDocument { get; set; }
        public string LinkedDocumentName { get; set; } = string.Empty;
        /// <summary>مرحلة من خطوة ضبط الجودة: يديرها قسم ضبط الجودة وحده، وتبقى آخر المراحل</summary>
        public bool IsQualityControl { get; set; }
        /// <summary>مرحلة «تقرير ضبط الجودة» الإلزامية: تُنشأ عند الإحالة إلى الجودة، لا تُحذف ولا يتغير اسمها</summary>
        public bool IsQualityReport { get; set; }
        public int SortOrder { get; set; }
        public decimal Weight { get; set; }
        public DateTime? PlannedStartDate { get; set; }
        public DateTime? PlannedEndDate { get; set; }
        public DateTime? ActualStartDate { get; set; }
        public DateTime? ActualEndDate { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public decimal Progress { get; set; }
        public int? ResponsibleDepartmentId { get; set; }
        public string? ResponsibleDepartmentName { get; set; }
        public string? ClosedByName { get; set; }
        public DateTime? ClosedAt { get; set; }
        public int TasksTotal { get; set; }
        public int TasksDone { get; set; }
        /// <summary>يضيف المستخدم مهمة في هذه المرحلة: القسم المسؤول عنها فقط (أو مدير النظام)، والمشروع والمرحلة مفتوحان</summary>
        public bool CanAddTask { get; set; }
        public byte[] RowVersion { get; set; } = [];
    }

    public class StudyProjectDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        /// <summary>طلب الدراسة جذر السلسلة وحالته (إعادة تفعيل مشروع فرع جغرافي تتطلب طلباً غير ملغى)</summary>
        public int RequestId { get; set; }
        public string RequestNumber { get; set; } = string.Empty;
        public int RequestStatus { get; set; }
        /// <summary>أمر البدء: لمشاريع المركزية فقط (null لمشروع فرع جغرافي)</summary>
        public int? StartOrderId { get; set; }
        public string? StartOrderNumber { get; set; }
        /// <summary>حالة أمر البدء (إعادة تفعيل مشروع المركزية الملغى تتطلب أمراً معتمداً)؛ 0 بلا أمر بدء</summary>
        public int StartOrderStatus { get; set; }
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        /// <summary>فرع الدراسة ومساره: 1 دورة كاملة، 2 تنسيق ومتابعة (يملأ التنسيق والارتباط سلسلته ويرفع مخططاته، ويوقّع تسليمه أولاً)</summary>
        public int StudyBranchId { get; set; }
        public int StudyBranchCode { get; set; }
        public string StudyBranchName { get; set; } = string.Empty;
        public int Track { get; set; }
        public string TrackName { get; set; } = string.Empty;
        /// <summary>موقع المشروع في سجل المواقع (منسوخ من الطلب، قد يكون فارغاً) — منه تظهر مشاريع الفرع على الخريطة</summary>
        public int? SiteId { get; set; }
        /// <summary>null حين المدير من خارج النظام؛ ManagerName = اسم الموظف أو الاسم من خارج النظام</summary>
        public int? ManagerUserId { get; set; }
        public string ManagerName { get; set; } = string.Empty;
        public string? ExternalManagerName { get; set; }
        public DateTime PlannedStartDate { get; set; }
        public DateTime PlannedEndDate { get; set; }
        public DateTime? ActualStartDate { get; set; }
        public DateTime? ActualEndDate { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
        /// <summary>
        /// خطوات ما بعد عمل الأقسام (إلزامية): 1 عمل الأقسام، 2 عند ضبط الجودة (مراحله ومهامه لقسم الجودة وحده، ومراحل العمل مقفلة)،
        /// 3 اعتمده ضبط الجودة (بانتظار مخطط التنفيذ الزمني)، 4 رُفع مخطط التنفيذ الزمني (بانتظار الطباعة والأرشفة)،
        /// 5 طُبعت المخططات وأُرشفت (تسليم المشروع قيد التوقيع، ثم مكتمل). إعادة الجودة أو رفض التسليم يعيدان إلى 1.
        /// </summary>
        public int QualityPhase { get; set; }
        public string QualityPhaseName { get; set; } = string.Empty;
        public DateTime? QualityReferredAt { get; set; }
        /// <summary>آخر إعادة من ضبط الجودة إلى الأقسام وسببها</summary>
        public DateTime? QualityReturnedAt { get; set; }
        public string? QualityReturnReason { get; set; }
        /// <summary>
        /// اعتماد ضبط الجودة (2026-12-12): في الخطوة 2 مع قيمة = بانتظار توقيع رئيس الفرع (مراحل الجودة مقفلة)، وتوقيعه ينقله إلى 3
        /// </summary>
        public DateTime? QualityApprovedAt { get; set; }
        public string? QualityApprovedByName { get; set; }
        /// <summary>توقيع رئيس الفرع على اعتماد الجودة (الخطوة 2 ← 3)؛ المشاريع المعتمدة قبل 2026-12-12 بلا قيمة</summary>
        public DateTime? QualityBranchHeadApprovedAt { get; set; }
        /// <summary>آخر رفض من رئيس الفرع لاعتماد الجودة وسببه: يعود المشروع إلى ضبط الجودة (الخطوة 2 بلا اعتماد)</summary>
        public DateTime? QualityBranchHeadReturnedAt { get; set; }
        public string? QualityBranchHeadReturnReason { get; set; }
        /// <summary>آخر تأكيد لرفع مخطط التنفيذ الزمني (الخطوة 4)</summary>
        public DateTime? ScheduleSubmittedAt { get; set; }
        public string? ScheduleSubmittedByName { get; set; }
        /// <summary>اكتمال تواقيع المخطط (الخطوة 4 بلا قيمة = قيد التوقيع، ومعها = بانتظار الطباعة والأرشفة)؛ الاسم = آخر موقّع</summary>
        public DateTime? ScheduleApprovedAt { get; set; }
        public string? ScheduleApprovedByName { get; set; }
        /// <summary>آخر رفض للمخطط من أحد موقّعيه (يعود إلى التخطيط) وسببه</summary>
        public DateTime? ScheduleReturnedAt { get; set; }
        public string? ScheduleReturnReason { get; set; }
        /// <summary>آخر تأكيد لطباعة المخططات وأرشفتها (الخطوة 5)؛ المشاريع التي سبقت الخطوة بلا قيمة</summary>
        public DateTime? ArchivedAt { get; set; }
        public string? ArchivedByName { get; set; }
        /// <summary>تأكيد تسليم المشروع (الديوان أو التنسيق والارتباط، 2026-12-10)؛ المسلَّمة بالتواقيع قبله بلا قيمة</summary>
        public DateTime? HandedOverAt { get; set; }
        public string? HandedOverByName { get; set; }
        /// <summary>تأكيد التسليم: ConfirmStudyProjectHandover (مشاريع فرعه، أي مسار)، والمشروع جارٍ بعد الطباعة والأرشفة (الخطوة 5)</summary>
        public bool CanConfirmHandover { get; set; }
        public decimal Progress { get; set; }
        public string CreatedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];

        public bool CanEdit { get; set; }
        public bool CanDelete { get; set; }
        public bool CanCancel { get; set; }
        public bool CanReactivate { get; set; }

        /// <summary>
        /// مخطط التنفيذ الزمني (2026-12-03): يراه صاحب الرؤية الكاملة ومن يملك رفعه. الرفع والاستبدال (UploadStudyExecutionSchedule، فرعه)
        /// والمشروع جارٍ في الخطوة 3 أو 4 بلا تسليم معلّق؛ والتأكيد في الخطوة 3 بعد رفع ملف PDF (في التفاصيل فقط)
        /// </summary>
        public bool CanViewSchedule { get; set; }
        public bool CanUploadSchedule { get; set; }
        public bool CanSubmitSchedule { get; set; }
        /// <summary>للموقّع الذي حان دوره في تواقيع المخطط (الخطوة 4): الموافقة أو الرفض بسبب — في التفاصيل فقط</summary>
        public bool CanApproveSchedule { get; set; }
        public bool CanReturnSchedule { get; set; }
        /// <summary>
        /// توقيع رئيس الفرع على اعتماد ضبط الجودة (2026-12-12): لمن حان دوره (SignStudyAsBranchHead، فرع المشروع، ولم يوقّع سطر الجودة)
        /// — الموافقة تنقل المشروع إلى مخطط التنفيذ الزمني، والرفض بسبب يعيده إلى ضبط الجودة. في التفاصيل فقط
        /// </summary>
        public bool CanApproveQualityAsBranchHead { get; set; }
        public bool CanReturnQualityAsBranchHead { get; set; }
        /// <summary>
        /// سطرا اعتماد ضبط الجودة (ضبط الجودة ثم رئيس الفرع) من آخر اعتماد — في التفاصيل فقط، لصاحب الرؤية الكاملة ولقسم الجودة
        /// ولموقّعيها. فارغة قبل أول اعتماد وللمشاريع المعتمدة قبل 2026-12-12
        /// </summary>
        public List<StudyApprovalDto> QualityApprovals { get; set; } = [];
        /// <summary>ملفا المخطط (PDF وXML) — في التفاصيل فقط ولمن يراه</summary>
        public List<StudyScheduleFileDto> ScheduleFiles { get; set; } = [];
        /// <summary>
        /// تواقيع اعتماد المخطط بترتيبها (2026-12-10): المركزية = إدارة التصميم، إدارة المشاريع، رئيس الفرع؛ والفرع الجغرافي = ضبط الجودة،
        /// التنسيق والارتباط، إدارة المشاريع، رئيس الفرع. آخر جولة فقط (التأكيد يستبدلها) — في التفاصيل فقط ولمن يرى المخطط
        /// </summary>
        public List<StudyApprovalDto> ScheduleApprovals { get; set; } = [];
        /// <summary>
        /// تقارير ضبط الجودة، جولة لكل تقرير والأحدث أولاً (IsCurrent = الجولة الحالية) — في التفاصيل فقط، لصاحب الرؤية الكاملة
        /// ولقسم ضبط الجودة. الملف من StudyProjects/QualityReport/{reportId}
        /// </summary>
        public List<StudyQualityReportDto> QualityReports { get; set; } = [];

        /// <summary>
        /// إحالة المشروع إلى ضبط الجودة: لمن يدير مراحل العمل (EditStudyProject + قاعدة المسار)، والمشروع جارٍ في عمل الأقسام،
        /// وفيه مرحلة عمل واحدة على الأقل وكل مراحل العمل مغلقة
        /// </summary>
        public bool CanReferToQuality { get; set; }
        /// <summary>اعتماد خطوة الجودة بالتوقيع: SignStudyAsQualityControl من قسم ضبط الجودة، وفي الخطوة مرحلة جودة واحدة على الأقل وكلها مغلقة</summary>
        public bool CanApproveQuality { get; set; }
        /// <summary>إعادة المشروع من ضبط الجودة إلى الأقسام بسبب: الصلاحية نفسها، والمشروع عند ضبط الجودة</summary>
        public bool CanReturnFromQuality { get; set; }

        /// <summary>
        /// مراحل الخطوة الحالية (2026-12-01): في عمل الأقسام مراحل العمل — مشروع الفرع الجغرافي يديره التنسيق والارتباط وحده، ومشروع
        /// المركزية لا يديره التنسيق ولا ضبط الجودة؛ وعند ضبط الجودة مراحل الجودة لقسمه وحده؛ وبعد اعتماده لا شيء.
        /// الأربعة = الصلاحية + فرع المشروع + المشروع مفتوح + هذه القاعدة. CanEditStages يشمل الترتيب، وCanCloseStages إعادة الفتح.
        /// </summary>
        public bool CanAddStage { get; set; }
        public bool CanEditStages { get; set; }
        public bool CanDeleteStages { get; set; }
        public bool CanCloseStages { get; set; }

        /// <summary>يرى المستخدم المشروع كاملاً (ViewFullStudyProject، أو مدير المشروع، أو مدير النظام)؛ وإلا تُخفى عنه المراحل والمهام والفريق والتواقيع خارج حدّه</summary>
        public bool CanViewFull { get; set; }
        /// <summary>1 كاملة، 2 مهام القسم، 3 مهام المكتب، 4 مهامي — ليشرح للمستخدم ما يراه</summary>
        public int ViewLevel { get; set; }
        public string ViewLevelName { get; set; } = string.Empty;

        /// <summary>في التفاصيل فقط</summary>
        public StudyChainDto? Chain { get; set; }
        public List<ProjectDepartmentDto> Departments { get; set; } = [];
        public List<ProjectStageDto> Stages { get; set; } = [];
        public List<StudyApprovalDto> Approvals { get; set; } = [];
    }

    public class StageTaskDto
    {
        public int Id { get; set; }
        public int StageId { get; set; }
        public string StageName { get; set; } = string.Empty;
        public int ProjectId { get; set; }
        public string ProjectCode { get; set; } = string.Empty;
        public string ProjectName { get; set; } = string.Empty;
        public int TargetType { get; set; }
        public string TargetTypeName { get; set; } = string.Empty;
        public string TargetName { get; set; } = string.Empty;
        public int? DepartmentId { get; set; }
        public int? OfficeId { get; set; }
        public int? AssigneeUserId { get; set; }
        public string AssignedByName { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime? PlannedStartDate { get; set; }
        public DateTime? PlannedEndDate { get; set; }
        public DateTime? ActualStartDate { get; set; }
        public DateTime? ActualEndDate { get; set; }
        public decimal Progress { get; set; }
        public decimal Weight { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];
        public bool CanEdit { get; set; }
        public bool CanUpdateProgress { get; set; }
        /// <summary>الحذف: CanEdit وليست مهمة رفع تقرير ضبط الجودة (الإلزامية لا تُحذف)</summary>
        public bool CanDelete { get; set; }

        /// <summary>
        /// مهمة «رفع تقرير ضبط الجودة» الإلزامية (2026-12-10): تكتمل برفع التقرير PDF (StudyTasks/QualityReport/{id})، ولا تُنجَز يدوياً
        /// دونه، ولا تُحذف ولا يتغير عنوانها
        /// </summary>
        public bool IsQualityReport { get; set; }
        /// <summary>تقرير الجولة الحالية (null = لم يُرفع بعد) — لمهمة التقرير فقط</summary>
        public StudyQualityReportDto? QualityReport { get; set; }
        /// <summary>رفع التقرير أو استبداله: المكلَّف بالمهمة (UpdateStudyTaskProgress)، والمشروع جارٍ عند ضبط الجودة، والمرحلة مفتوحة</summary>
        public bool CanUploadReport { get; set; }
    }

    public class DesignApprovalDto
    {
        public int Id { get; set; }
        public int VersionId { get; set; }
        public string VersionLabel { get; set; } = string.Empty;
        public int DrawingId { get; set; }
        public string DrawingName { get; set; } = string.Empty;
        public int ProjectId { get; set; }
        public string ProjectCode { get; set; } = string.Empty;
        public string CdaNumber { get; set; } = string.Empty;
        public DateTime CdaDate { get; set; }
        public string? Content { get; set; }
        public string? TechnicalNotes { get; set; }
        public int Decision { get; set; }
        public string DecisionName { get; set; } = string.Empty;
        public string CreatedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];
        /// <summary>يُعدَّل ويُحذف قبل أول توقيع فقط</summary>
        public bool CanEdit { get; set; }
        public List<StudyApprovalDto> Approvals { get; set; } = [];
    }

    public class ArchitecturalVersionDto
    {
        public int Id { get; set; }
        public int DrawingId { get; set; }
        public int VersionNumber { get; set; }
        public string Label { get; set; } = string.Empty;
        public DateTime VersionDate { get; set; }
        public string? Content { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public string CreatedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];
        public int? DesignApprovalId { get; set; }
        public string? DesignApprovalNumber { get; set; }
        public int? DesignApprovalDecision { get; set; }
    }

    public class StudyDrawingDto
    {
        public int Id { get; set; }
        public int ProjectId { get; set; }
        public string ProjectCode { get; set; } = string.Empty;
        public int Kind { get; set; }
        public string KindName { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string DrawingNumber { get; set; } = string.Empty;
        public DateTime DrawingDate { get; set; }
        public string? Description { get; set; }
        public int DepartmentId { get; set; }
        public string DepartmentName { get; set; } = string.Empty;
        public int? OfficeId { get; set; }
        public string? OfficeName { get; set; }
        public int PreparedByUserId { get; set; }
        public string PreparedByName { get; set; } = string.Empty;
        public int? BasedOnVersionId { get; set; }
        public string? BasedOnVersionLabel { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];
        public bool CanEdit { get; set; }
        public bool CanReview { get; set; }
        /// <summary>مخطط مشروع فرع جغرافي: رفعه التنسيق والارتباط كما ورد، فهو معتمد عند رفعه بلا مراجعة ولا CDA (2026-12-05)</summary>
        public bool IsRegional { get; set; }
        /// <summary>فرع الدراسة الذي أعدّ المخطط (الشمالية…) — للأفرع الجغرافية فقط، وnull في المركزية</summary>
        public string? SourceBranchName { get; set; }
        /// <summary>للمعماري فقط (في التفاصيل)</summary>
        public List<ArchitecturalVersionDto> Versions { get; set; } = [];
    }

    public class StudyAttachmentDto
    {
        public int Id { get; set; }
        public int OwnerType { get; set; }
        public int OwnerId { get; set; }
        public int AttachmentTypeId { get; set; }
        public string AttachmentTypeName { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        /// <summary>بالبايت</summary>
        public long Size { get; set; }
        public bool Previewable { get; set; }
        public string UploadedByName { get; set; } = string.Empty;
        public DateTime UploadedAt { get; set; }
        public bool CanDelete { get; set; }
    }

    public record StudyAttachmentContentDto(string FileName, string ContentType, Stream Content, bool Previewable);

    /// <summary>
    /// صفحة «الطباعة والأرشفة» (2026-12-05): بعد تأكيد مخطط التنفيذ الزمني يعرض مكتب الطباعة والأرشفة مخططات المشروع كلها بملفاتها
    /// ليطبعها (PDF والصور) أو ينزّلها (ما لا يُطبع من المتصفح)، ثم يؤكد الخطوة فيُرسَل المشروع للتسليم.
    /// </summary>
    public class StudyProjectArchiveDto
    {
        public int ProjectId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public int QualityPhase { get; set; }
        public string QualityPhaseName { get; set; } = string.Empty;
        public int Track { get; set; }
        public string TrackName { get; set; } = string.Empty;
        public string StudyBranchName { get; set; } = string.Empty;
        /// <summary>اسم الموظف أو الاسم من خارج النظام (ExternalManagerName غير فارغ حينها)</summary>
        public string ManagerName { get; set; } = string.Empty;
        public string? ExternalManagerName { get; set; }
        public DateTime? ScheduleSubmittedAt { get; set; }
        public string? ScheduleSubmittedByName { get; set; }
        public DateTime? ScheduleApprovedAt { get; set; }
        public string? ScheduleApprovedByName { get; set; }
        public DateTime? ArchivedAt { get; set; }
        public string? ArchivedByName { get; set; }
        /// <summary>مكتب الطباعة والأرشفة (ArchiveStudyProjectDrawings) والمشروع جارٍ بعد اكتمال تواقيع مخطط التنفيذ الزمني (الخطوة 4)</summary>
        public bool CanConfirm { get; set; }
        /// <summary>خط الخطوات (عقدتا الطباعة والأرشفة وتسليم المشروع بعد المخطط الزمني)</summary>
        public StudyChainDto? Chain { get; set; }
        public List<StudyArchiveDrawingDto> Drawings { get; set; } = [];
        /// <summary>
        /// تقرير ضبط الجودة الذي اعتُمدت به الجودة (PDF، يُطبع ويُؤرشف مع المخططات) — null للمشاريع التي سبقت التقرير الإلزامي.
        /// الملف من StudyProjects/QualityReport/{id}
        /// </summary>
        public StudyQualityReportDto? QualityReport { get; set; }
        public DateTime? QualityApprovedAt { get; set; }
        public string? QualityApprovedByName { get; set; }
    }

    /// <summary>
    /// مخطط في صفحة الطباعة والأرشفة: ملفاته المرفوعة عليه، وللمعماري ملفات النسخة التي تُطبع
    /// (آخر نسخة معتمدة، وإلا آخر نسخة مع حالتها). Previewable في الملف = يُطبع من المتصفح (PDF والصور)، والباقي يُنزَّل.
    /// </summary>
    public class StudyArchiveDrawingDto
    {
        public int Id { get; set; }
        public int Kind { get; set; }
        public string KindName { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string DrawingNumber { get; set; } = string.Empty;
        public DateTime DrawingDate { get; set; }
        public string DepartmentName { get; set; } = string.Empty;
        public int Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public int? VersionId { get; set; }
        public string? VersionLabel { get; set; }
        public int? VersionStatus { get; set; }
        public string? VersionStatusName { get; set; }
        public List<StudyAttachmentDto> Files { get; set; } = [];
    }

    /// <summary>ملف من مخطط التنفيذ الزمني للمشروع: 1 PDF (إلزامي)، 2 XML اختياري (Primavera P6 أو MS Project)</summary>
    /// <summary>تقرير ضبط الجودة (PDF) لجولة إحالة: IsCurrent = تقرير الجولة الحالية (QualityReferredAt)</summary>
    public class StudyQualityReportDto
    {
        public int Id { get; set; }
        public DateTime ReferredAt { get; set; }
        public bool IsCurrent { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public long Size { get; set; }
        public string UploadedByName { get; set; } = string.Empty;
        public DateTime UploadedAt { get; set; }
    }

    public class StudyScheduleFileDto
    {
        public int Id { get; set; }
        public int Kind { get; set; }
        public string KindName { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public long Size { get; set; }
        public string UploadedByName { get; set; } = string.Empty;
        public DateTime UploadedAt { get; set; }
    }

    /// <summary>
    /// مخطط التنفيذ الزمني مقروءاً من ملف XML (Primavera P6 أو MS Project) للعرض التفاعلي. التواريخ كما في الملف (محلية بلا منطقة زمنية).
    /// TaskCount العدد الكلي؛ Truncated = أكثر من 10000 مهمة فأُعيد أولها.
    /// </summary>
    public class StudyScheduleTimelineDto
    {
        /// <summary>صيغة الملف: «Primavera P6» أو «MS Project»</summary>
        public string Format { get; set; } = string.Empty;
        public string? Title { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? FinishDate { get; set; }
        /// <summary>تاريخ الحالة (Status Date في MS Project، Data Date في P6): حتى متى حُدِّث الإنجاز، إن وُجد</summary>
        public DateTime? StatusDate { get; set; }
        public int TaskCount { get; set; }
        public bool Truncated { get; set; }
        public List<StudyScheduleTaskDto> Tasks { get; set; } = [];
    }

    public class StudyScheduleTaskDto
    {
        /// <summary>المعرّف الثابت في الملف (تشير إليه الارتباطات)؛ عقدة WBS من P6 بسالب معرّفها</summary>
        public int Uid { get; set; }
        /// <summary>رقم السطر (ترتيب العرض)</summary>
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        /// <summary>رمز WBS (MS Project، وعُقد P6)، أو رمز النشاط Activity ID في P6</summary>
        public string? Wbs { get; set; }
        /// <summary>1 = أعلى مستوى؛ المهمة التلخيصية أب ما يليها بمستوى أعمق</summary>
        public int OutlineLevel { get; set; }
        public DateTime? Start { get; set; }
        public DateTime? Finish { get; set; }
        public DateTime? ActualStart { get; set; }
        public DateTime? ActualFinish { get; set; }
        /// <summary>الخط الأساسي (Baseline 0) إن حُفظ في الملف</summary>
        public DateTime? BaselineStart { get; set; }
        public DateTime? BaselineFinish { get; set; }
        /// <summary>المدة بأيام العمل</summary>
        public decimal DurationDays { get; set; }
        public int PercentComplete { get; set; }
        public bool IsSummary { get; set; }
        public bool IsMilestone { get; set; }
        public bool IsCritical { get; set; }
        /// <summary>أسماء الموارد المسندة مفصولة بـ «، »</summary>
        public string? Resources { get; set; }
        public string? Notes { get; set; }
        public List<StudySchedulePredecessorDto> Predecessors { get; set; } = [];
    }

    public class StudySchedulePredecessorDto
    {
        public int Uid { get; set; }
        /// <summary>0 FF، 1 FS، 2 SF، 3 SS (كما في MSPDI)</summary>
        public int Type { get; set; }
        public string TypeName { get; set; } = string.Empty;
        public decimal LagDays { get; set; }
    }

    public class StudyActivityLogDto
    {
        public int Id { get; set; }
        public int EntityType { get; set; }
        public string EntityTypeName { get; set; } = string.Empty;
        public int EntityId { get; set; }
        public int Action { get; set; }
        public string ActionName { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string? Details { get; set; }
        public int UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>توقيع في نموذج مطبوع: الصورة هي نسخة التوقيع المحفوظة وقت القرار (Data URL)، وnull تعني مربعاً فارغاً</summary>
    public class StudyPrintSignatureDto
    {
        public int SignerRole { get; set; }
        public string SignerRoleName { get; set; } = string.Empty;
        public int Decision { get; set; }
        public string DecisionName { get; set; } = string.Empty;
        public string? SignerName { get; set; }
        public string? JobTitle { get; set; }
        public DateTime? DecidedAt { get; set; }
        public string? DecidedAtHijri { get; set; }
        public string? Note { get; set; }
        public string? Image { get; set; }
    }

    /// <summary>نموذج ورقي للطباعة: ترويسة (الرقم، فرع الدراسة، التاريخ الميلادي والهجري) + المستند كاملاً + التواقيع. يُملأ واحد فقط من المستندات الخمسة</summary>
    public class StudyPrintDto
    {
        public string DocumentType { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Number { get; set; } = string.Empty;
        public string BranchName { get; set; } = string.Empty;
        public DateTime DocumentDate { get; set; }
        /// <summary>التاريخ الهجري yyyy/MM/dd بقاعدة طباعة الإجازة (VacationRules.HijriDayOffset)</summary>
        public string DocumentDateHijri { get; set; } = string.Empty;
        /// <summary>CDA فقط: رقم أمر بدء المشروع</summary>
        public string? StartOrderNumber { get; set; }
        public StudyRequestDto? Request { get; set; }
        public StudyAssignmentDto? Assignment { get; set; }
        public StudyResponseDto? Response { get; set; }
        public StudyStartOrderDto? StartOrder { get; set; }
        public DesignApprovalDto? DesignApproval { get; set; }
        public StudyDiwanTransactionDto? DiwanTransaction { get; set; }
        public List<StudyPrintSignatureDto> Signatures { get; set; } = [];
    }

    // ==================== معاملة الديوان ====================

    public class StudyDiwanTransactionDto : StudyDocumentDtoBase
    {
        public int Id { get; set; }
        public string TransactionNumber { get; set; } = string.Empty;
        public int ResponseId { get; set; }
        public string ResponseNumber { get; set; } = string.Empty;
        public int ResponseStatus { get; set; }
        public int AssignmentId { get; set; }
        public string AssignmentNumber { get; set; } = string.Empty;
        public string? ProjectCode { get; set; }
        public int RequestId { get; set; }
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public string MainBeneficiary { get; set; } = string.Empty;
        public string? SubBeneficiary { get; set; }
        /// <summary>التوصية الفنية للرد: «غير متاح» يغلق السلسلة بلا أمر بدء</summary>
        public int Recommendation { get; set; }
        public string RecommendationName { get; set; } = string.Empty;
        public string DispatchNumber { get; set; } = string.Empty;
        public DateTime DispatchDate { get; set; }
        public string? ReplyNumber { get; set; }
        public DateTime? ReplyDate { get; set; }
        public int? CentralDecision { get; set; }
        public string? CentralDecisionName { get; set; }
        public string? Notes { get; set; }
        /// <summary>المرحلة (StudyDiwanStage) واسمها: تفصيل status وأين المعاملة الآن</summary>
        public int Stage { get; set; }
        public string StageName { get; set; } = string.Empty;
        /// <summary>رقم الجولة الحالية (يزيد مع كل صادر جديد بعد رفض مركزي)</summary>
        public int RoundNumber { get; set; }
        /// <summary>الجولات المغلقة بالترتيب: صف لكل إحالة من رئيس الفرع</summary>
        public List<StudyDiwanRoundDto> Rounds { get; set; } = [];
        /// <summary>يصدر أمر البدء منها (معتمدة بقرار موافقة، والتوصية ليست «غير متاح»، ولا أمر بدء للرد)</summary>
        public bool CanCreateStartOrder { get; set; }
        /// <summary>رئيس الفرع: يحيلها إلى مدير المشاريع بموافقة أو برفض (Refer)، أو يعيدها إلى الديوان (Return)</summary>
        public bool CanRefer { get; set; }
        public bool CanReturn { get; set; }
        /// <summary>مدير المشاريع: يختار التعديل التخطيطي أو الفني بعد الرفض المركزي (RequestRevision)</summary>
        public bool CanRequestRevision { get; set; }
    }

    /// <summary>جولة مغلقة من معاملة الديوان</summary>
    public class StudyDiwanRoundDto
    {
        public int RoundNumber { get; set; }
        public string DispatchNumber { get; set; } = string.Empty;
        public DateTime DispatchDate { get; set; }
        public string ReplyNumber { get; set; } = string.Empty;
        public DateTime ReplyDate { get; set; }
        public int CentralDecision { get; set; }
        public string CentralDecisionName { get; set; } = string.Empty;
        public int ReferredByUserId { get; set; }
        public string ReferredByName { get; set; } = string.Empty;
        public DateTime ReferredAt { get; set; }
        public string? ReferralNote { get; set; }
        /// <summary>1 تخطيطي، 2 فني — فارغ للموافقة أو قبل اختيار مدير المشاريع</summary>
        public int? RevisionKind { get; set; }
        public string? RevisionKindName { get; set; }
        public string? RevisionByName { get; set; }
        public DateTime? RevisionAt { get; set; }
        public string? RevisionReason { get; set; }
    }
}
