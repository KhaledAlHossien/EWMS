namespace Application.DTOs.Request
{
    // ════════════════════ فرع الدراسات المركزية: نماذج الإدخال ════════════════════
    // القيم الرقمية للتعدادات كما في Domain.Entities.CentralStudiesBranch (وقوائمها في GET api/StudyLookups/Enums).
    // RowVersion اختياري في التعديل: إن أُرسل يُرفض الحفظ إذا عدّل غيرك السجل بعد أن فتحته.

    /// <summary>نوع مرحلة</summary>
    /// <summary>فرع دراسة (المركزية أو فرع جغرافي) — BranchId عند الإنشاء ولنظرة المؤسسة فقط (غيرهم فرعه)</summary>
    public class StudyBranchFormDto
    {
        public int? BranchId { get; set; }
        /// <summary>الرقم الذي يبدأ به كود المشروع: المركزية 0، الشمالية 1، الجنوبية 2، الوسطى 3، الغربية 4، الشرقية 5</summary>
        public int Code { get; set; }
        public string Name { get; set; } = string.Empty;
        /// <summary>1 دورة كاملة، 2 تنسيق ومتابعة</summary>
        public int Track { get; set; }
        public bool IsActive { get; set; } = true;
    }

    /// <summary>عنصر قائمة بسيطة: نوع مرفق أو اختصاص هندسي أو جهة مستفيدة</summary>
    public class StudyLookupFormDto
    {
        public string Name { get; set; } = string.Empty;
        /// <summary>مطلوب للجهات المستفيدة فقط</summary>
        public string? Code { get; set; }
        public bool IsActive { get; set; } = true;
    }

    /// <summary>جهة فرعية: تتبع جهة مستفيدة رئيسية واحدة</summary>
    public class StudySubBeneficiaryFormDto
    {
        public int MainBeneficiaryId { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }

    /// <summary>بحث المستندات: الحالة، نص (الرقم أو الجهة أو الكود)، الفرع (لنظرة المؤسسة)، الفترة</summary>
    public class StudyDocumentFilterDto
    {
        public int? Status { get; set; }
        public string? Search { get; set; }
        public int? BranchId { get; set; }
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        /// <summary>المشاريع فقط: مشاريع موقع واحد من سجل المواقع (تتجاهله بقية المستندات)</summary>
        public int? SiteId { get; set; }
        /// <summary>الطلبات والمشاريع فقط: فرع دراسة واحد (المركزية أو فرع جغرافي)</summary>
        public int? StudyBranchId { get; set; }
        /// <summary>معاملات الديوان فقط: مرحلة واحدة (5 = رفض مركزي بانتظار مدير المشاريع…)</summary>
        public int? DiwanStage { get; set; }
        /// <summary>المشاريع فقط: خطوة ضبط الجودة (2 = بانتظار ضبط الجودة — قائمة عمل قسم الجودة)</summary>
        public int? QualityPhase { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class StudyCancelDto
    {
        public string Reason { get; set; } = string.Empty;
    }

    /// <summary>إعادة المشروع من ضبط الجودة إلى الأقسام — السبب إلزامي (يُحفظ في المشروع وسجل الدراسة)</summary>
    public class StudyQualityReturnDto
    {
        public string Reason { get; set; } = string.Empty;
    }

    /// <summary>إعادة إدارة التصميم مخطط التنفيذ الزمني إلى التخطيط — السبب إلزامي (يُحفظ في المشروع وسجل الدراسة)</summary>
    public class StudyScheduleReturnDto
    {
        public string Reason { get; set; } = string.Empty;
    }

    /// <summary>الرقم الرسمي لطلب شفهي وصل كتابه: يحل محل XXX في الطلب وفي كود المشروع</summary>
    public class StudyRequestOfficialNumberDto
    {
        public string RequestNumber { get; set; } = string.Empty;
        public byte[]? RowVersion { get; set; }
    }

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

    /// <summary>التكليف الداخلي (IPA) — RequestId يُقرأ عند الإنشاء فقط</summary>
    public class StudyAssignmentFormDto
    {
        public int RequestId { get; set; }
        public int FollowingDepartmentId { get; set; }
        public DateTime AssignmentDate { get; set; }
        /// <summary>يُستخدم عند غياب رقم أرشيف ديوان الإدارة من الطلب المرتبط.</summary>
        public string? AdminArchiveNumber { get; set; }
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
        /// <summary>1 عاجل جداً وسري، 2 عاجل، 3 عادي</summary>
        public int Priority { get; set; }
        public byte[]? RowVersion { get; set; }
    }

    /// <summary>إشعار الرد — AssignmentId عند الإنشاء فقط. الأجزاء تُستبدل كاملة عند كل حفظ</summary>
    /// <summary>جزء القسم المتابع من إشعار الرد (الإنشاء والتعديل): يملؤه موظفو القسم المتابع للتكليف</summary>
    public class StudyResponseFormDto
    {
        public int AssignmentId { get; set; }
        public DateTime ResponseDate { get; set; }
        /// <summary>مدير المشروع المقترح (اختياري): موظف أو اسم من خارج النظام، لا الاثنان</summary>
        public int? ProposedManagerUserId { get; set; }
        public string? ProposedExternalManagerName { get; set; }
        /// <summary>1 قبول، 2 تعديل، 3 غير متاح</summary>
        public int Recommendation { get; set; }
        /// <summary>مساحة الموقع العام (حقل واحد للرد)</summary>
        public decimal? SiteArea { get; set; }
        /// <summary>ملاحظة بجانب مساحة الموقع العام (اختيارية)</summary>
        public string? SiteNote { get; set; }
        /// <summary>التكلفة المبدئية (حقل واحد للرد، بجانب جدول البنود)</summary>
        public decimal? InitialCost { get; set; }
        public bool CostsInUsd { get; set; }
        public decimal? UsdToSypRate { get; set; }
        public List<ResponseBuildingFormDto> Buildings { get; set; } = [];
        public List<ResponseCostItemFormDto> CostItems { get; set; } = [];
        public byte[]? RowVersion { get; set; }
    }

    /// <summary>جزء التخطيط وإدارة المشاريع (PUT UpdatePlanning): الكوادر والموارد اللوجستية والمدة</summary>
    public class StudyResponsePlanningFormDto
    {
        public int? RequiredDays { get; set; }
        public List<ResponseStaffFormDto> StaffEstimates { get; set; } = [];
        public List<StudyItemFormDto> LogisticItems { get; set; } = [];
        public byte[]? RowVersion { get; set; }
    }

    /// <summary>مدة مكتب التخطيط (PUT PlanningOfficeDays): null يمسحها</summary>
    public class StudyResponsePlanningOfficeDaysFormDto
    {
        public int? PlanningOfficeDays { get; set; }
        public byte[]? RowVersion { get; set; }
    }

    public class ResponseBuildingFormDto
    {
        /// <summary>1 إعادة تأهيل، 2 إنشاء جديد، 3 إعادة تأهيل جزئي (سطر واحد لكل نوع)</summary>
        public int BuildingType { get; set; }
        public int BuildingCount { get; set; }
        public decimal BuildingsArea { get; set; }
        public List<ResponseBuildingDetailFormDto> Details { get; set; } = [];
    }

    public class ResponseBuildingDetailFormDto
    {
        public string Code { get; set; } = string.Empty;
        public string Function { get; set; } = string.Empty;
        /// <summary>مساحة المبنى الواحد</summary>
        public decimal Area { get; set; }
        /// <summary>عدد تكرارات المبنى، 1 إن لم يُرسل</summary>
        public int Repetitions { get; set; } = 1;
        public string? Note { get; set; }
    }

    public class ResponseCostItemFormDto
    {
        public string Description { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        /// <summary>تكرار مبنى البند (= تكرار سطر التفاصيل المقابل)، 1 إن لم يُرسل</summary>
        public int Repetitions { get; set; } = 1;
    }

    public class ResponseStaffFormDto
    {
        public int DisciplineId { get; set; }
        public int StaffCount { get; set; }
    }

    /// <summary>بند مورد: لوجستي مقترح في الرد، أو مخصص في أمر البدء</summary>
    public class StudyItemFormDto
    {
        public string Item { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public string? Note { get; set; }
    }

    /// <summary>أمر بدء الدراسة (PIO) — معرّف كتاب الموافقة المركزي المحال عند الإنشاء فقط</summary>
    public class StudyStartOrderFormDto
    {
        /// <summary>معاملة ديوان معتمدة بقرار موافقة مركزي</summary>
        public int DiwanTransactionId { get; set; }
        public int CompetentDepartmentId { get; set; }
        /// <summary>مدير المشروع: موظف (ProjectManagerUserId) أو اسم من خارج النظام (ExternalManagerName)، واحد بالضبط</summary>
        public int? ProjectManagerUserId { get; set; }
        public string? ExternalManagerName { get; set; }
        public DateTime OrderDate { get; set; }
        public DateTime StudyStartDate { get; set; }
        public DateTime StudyDeadline { get; set; }
        public List<StartOrderEngineerFormDto> Engineers { get; set; } = [];
        public List<StudyItemFormDto> Resources { get; set; } = [];
        public byte[]? RowVersion { get; set; }
    }

    public class StartOrderEngineerFormDto
    {
        public int EngineerUserId { get; set; }
        public int DisciplineId { get; set; }
    }

    /// <summary>قرار موقّع: 2 معتمد، 3 معتمد مع ملاحظات (الملاحظة مطلوبة)، 4 مرفوض (السبب مطلوب)</summary>
    public class StudyDecisionDto
    {
        public int Decision { get; set; }
        public string? Note { get; set; }
    }

    /// <summary>المشروع — StartOrderId و Code عند الإنشاء فقط (الكود يُنسخ من التكليف، ويُطلب هنا إن خلا التكليف منه)</summary>
    public class StudyProjectFormDto
    {
        public int StartOrderId { get; set; }
        public string? Code { get; set; }
        public string Name { get; set; } = string.Empty;
        public DateTime PlannedStartDate { get; set; }
        public DateTime PlannedEndDate { get; set; }
        public DateTime? ActualStartDate { get; set; }
        /// <summary>
        /// عند التعديل فقط (عند الإنشاء يُنسخ المدير من أمر البدء): موظف (ManagerUserId) أو اسم من خارج النظام (ExternalManagerName).
        /// الاثنان فارغان = بلا تغيير، والاثنان معاً = 400.
        /// </summary>
        public int? ManagerUserId { get; set; }
        public string? ExternalManagerName { get; set; }
        /// <summary>عند التعديل فقط: 1 جارٍ أو 2 معلّق (الإكمال بالاعتماد والإلغاء بـ Cancel)</summary>
        public int? Status { get; set; }
        public byte[]? RowVersion { get; set; }
    }

    public class ProjectDepartmentFormDto
    {
        public int DepartmentId { get; set; }
    }

    public class ProjectMemberFormDto
    {
        public int UserId { get; set; }
        public string? RoleTitle { get; set; }
    }

    /// <summary>مرحلة عمل — ProjectId عند الإنشاء فقط؛ مراحل المستندات لا تُنشأ ولا تُعدَّل من هنا</summary>
    public class StudyStageFormDto
    {
        public int ProjectId { get; set; }
        /// <summary>اسم المرحلة (فريد في المشروع) — لا أنواع مراحل ثابتة</summary>
        public string Name { get; set; } = string.Empty;
        public decimal Weight { get; set; }
        public DateTime? PlannedStartDate { get; set; }
        public DateTime? PlannedEndDate { get; set; }
        public DateTime? ActualStartDate { get; set; }
        /// <summary>
        /// مشروع الفرع الجغرافي: قسم التنسيق والارتباط دائماً (يُملأ تلقائياً إن تُرك فارغاً)؛ مشروع المركزية: أي قسم من فرعه
        /// غير التنسيق والارتباط، أو فارغ
        /// </summary>
        public int? ResponsibleDepartmentId { get; set; }
        /// <summary>عند التعديل فقط: 1 لم تبدأ أو 2 جارية (الإغلاق بـ Close)</summary>
        public int? Status { get; set; }
        public byte[]? RowVersion { get; set; }
    }

    public class ReorderStudyStagesDto
    {
        /// <summary>كل مراحل المشروع بالترتيب الجديد</summary>
        public List<int> StageIds { get; set; } = [];
    }

    /// <summary>مهمة مرحلة — StageId عند الإنشاء فقط. يُملأ عمود الإسناد المطابق لـ TargetType فقط</summary>
    public class StudyTaskFormDto
    {
        public int StageId { get; set; }
        /// <summary>1 قسم مشارك، 2 مكتب من قسم مشارك، 3 عضو في فريق المشروع</summary>
        public int TargetType { get; set; }
        public int? DepartmentId { get; set; }
        public int? OfficeId { get; set; }
        public int? AssigneeUserId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime? PlannedStartDate { get; set; }
        public DateTime? PlannedEndDate { get; set; }
        public decimal Weight { get; set; }
        public byte[]? RowVersion { get; set; }
    }

    /// <summary>تحديث الإنجاز من المكلَّف: النسبة 0–100 والحالة (3 = منجزة تجعل النسبة 100)</summary>
    public class StudyTaskProgressDto
    {
        public decimal Progress { get; set; }
        public int Status { get; set; }
    }

    /// <summary>مخطط — ProjectId و Kind عند الإنشاء فقط (1 معماري، 2 إنشائي، 3 كهرباء وميكانيك، 4 داخلي، 5 تقني)</summary>
    public class StudyDrawingFormDto
    {
        public int ProjectId { get; set; }
        public int Kind { get; set; }
        public string Name { get; set; } = string.Empty;
        public string DrawingNumber { get; set; } = string.Empty;
        public DateTime DrawingDate { get; set; }
        public string? Description { get; set; }
        /// <summary>عند الإنشاء ولنظرة المؤسسة فقط: القسم المُصدِر (غيرهم يصدر المخطط باسم قسمه)</summary>
        public int? DepartmentId { get; set; }
        /// <summary>لغير المعماري: نسخة معمارية معتمدة من المشروع نفسه</summary>
        public int? BasedOnVersionId { get; set; }
        /// <summary>عند التعديل فقط: 1 قيد الإعداد أو 2 بانتظار المراجعة (الاعتماد بالمراجعة أو CDA)</summary>
        public int? Status { get; set; }
        public byte[]? RowVersion { get; set; }
    }

    public class StudyDrawingReviewDto
    {
        public bool Approve { get; set; }
        public string? Note { get; set; }
    }

    public class ArchitecturalVersionFormDto
    {
        public DateTime VersionDate { get; set; }
        public string? Content { get; set; }
        public byte[]? RowVersion { get; set; }
    }

    /// <summary>اعتماد المخططات الأولي (CDA) — VersionId عند الإنشاء فقط</summary>
    public class DesignApprovalFormDto
    {
        public int VersionId { get; set; }
        public DateTime CdaDate { get; set; }
        public string? Content { get; set; }
        public string? TechnicalNotes { get; set; }
        public byte[]? RowVersion { get; set; }
    }

    // ==================== معاملة الديوان ====================

    /// <summary>
    /// معاملة الديوان (موظف الديوان): الإنشاء يحمل responseId (رد معتمد بلا معاملة) والصادر إلى الديوان المركزي؛ الرد المركزي
    /// (رقمه وتاريخه) يُكمَل بالتعديل قبل الإرسال إلى رئيس الفرع. لا قرار فيه: رئيس الفرع يقرؤه ويحدده عند الإحالة. يُرسل كاملاً في كل حفظ.
    /// </summary>
    public class StudyDiwanTransactionFormDto
    {
        public int ResponseId { get; set; }
        public string DispatchNumber { get; set; } = string.Empty;
        public DateTime DispatchDate { get; set; }
        public string? ReplyNumber { get; set; }
        public DateTime? ReplyDate { get; set; }
        public string? Notes { get; set; }
        public byte[]? RowVersion { get; set; }
    }

    /// <summary>إحالة رئيس الفرع إلى مدير المشاريع: قرار الديوان المركزي كما في الكتاب (1 موافقة، 2 رفض — الملاحظة إلزامية)</summary>
    public class StudyDiwanReferFormDto
    {
        public int CentralDecision { get; set; }
        public string? Note { get; set; }
        public byte[]? RowVersion { get; set; }
    }

    /// <summary>إعادة رئيس الفرع المعاملة إلى الديوان لتصحيحها أو تصحيح مرفقاتها (السبب إلزامي)</summary>
    public class StudyDiwanReturnFormDto
    {
        public string Reason { get; set; } = string.Empty;
        public byte[]? RowVersion { get; set; }
    }

    /// <summary>اختيار مدير المشاريع بعد الرفض المركزي: 1 تعديل تخطيطي (يعدّله ويوقّعه بنفسه)، 2 تعديل فني (إلى القسم المتابع)</summary>
    public class StudyDiwanRevisionFormDto
    {
        public int Kind { get; set; }
        public string Reason { get; set; } = string.Empty;
        public byte[]? RowVersion { get; set; }
    }
}
