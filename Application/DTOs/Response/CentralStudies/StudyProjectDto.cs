namespace Application.DTOs.Response.CentralStudies
{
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
        /// 3 اعتمده ضبط الجودة (بانتظار الجدول الزمني لتنفيذ المشروع)، 4 رُفع الجدول الزمني لتنفيذ المشروع (بانتظار الطباعة والأرشفة)،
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
        /// <summary>آخر تأكيد لرفع الجدول الزمني لتنفيذ المشروع (الخطوة 4)</summary>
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
        /// <summary>
        /// الإصدار (2026-12-20): 1 ثم يزيد بإعادة فتح المشروع المسلَّم. VersionLabel = "V2"… للعرض بجانب الكود
        /// </summary>
        public int Version { get; set; }
        public string VersionLabel => $"V{Version}";
        /// <summary>إعادة فتح المشروع المسلَّم كإصدار جديد: ReopenStudyProject (مشاريع فرعه) والمشروع مكتمل</summary>
        public bool CanReopen { get; set; }
        /// <summary>تعديل تاريخ نهاية المشروع بسبب (StudyProjects/EndDate): من يعدّل المشروع ويدير خطته، والمشروع جارٍ أو معلّق</summary>
        public bool CanChangeEndDate { get; set; }
        /// <summary>التفاصيل فقط: إصدارات إعادة الفتح، الأحدث أولاً (فارغة لمشروع لم يُعَد فتحه)</summary>
        public List<StudyProjectRevisionDto> VersionHistory { get; set; } = [];
        /// <summary>التفاصيل فقط، لصاحب الرؤية الكاملة: تعديلات تواريخ النهاية في المشروع ومراحله ومهامه، الأحدث أولاً</summary>
        public List<StudyEndDateChangeDto> EndDateHistory { get; set; } = [];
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
        /// الجدول الزمني لتنفيذ المشروع (2026-12-03): يراه صاحب الرؤية الكاملة ومن يملك رفعه. الرفع والاستبدال (UploadStudyExecutionSchedule، فرعه)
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
        /// — الموافقة تنقل المشروع إلى الجدول الزمني لتنفيذ المشروع، والرفض بسبب يعيده إلى ضبط الجودة. في التفاصيل فقط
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
}
