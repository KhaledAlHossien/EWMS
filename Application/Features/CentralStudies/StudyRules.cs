using Application.Common;
using Domain.Entities.CentralStudiesBranch;
using Domain.Entities.Identity;
using Domain.Enums.CentralStudiesBranch;

namespace Application.Features.CentralStudies
{
    /// <summary>
    /// قواعد فرع الدراسات المركزية — المصدر الوحيد: الأسماء العربية، الترقيم، التواقيع المطلوبة لكل مستند وصلاحية كل صفة،
    /// حدود السجلات (فرع الدراسة)، ونسب التقدم.
    /// </summary>
    public static class StudyRules
    {
        public const int MaxPageSize = 100;
        /// <summary>أقصى مهام تعيدها StudyTasks/ByProject (لمخطط Gantt) — يتجاوزها الرد مقطوعاً مع ترويسة X-Truncated</summary>
        public const int MaxProjectTasks = 2000;
        public const string OutOfScope = "هذا السجل خارج حدود فرعك";

        /// <summary>نص اختياري: الفراغ يصبح null والباقي يُقصّ (كان ضمن معالج الطلبات)</summary>
        public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        /// <summary>
        /// منسق المشروع (2026-12-12): موظف في النظام أو اسم من خارج النظام، لا الاثنان. الاسم يُقصّ ولا يتجاوز 200 حرف،
        /// ولا يُقارن بالمستخدمين ولا يمنح رؤية أو إشعاراً.
        /// </summary>
        public const int ExternalManagerMaxLength = 200;
        public const string ManagerMissing = "اختر منسق المشروع أو اكتب اسمه";
        public const string ManagerBoth = "اختر منسق المشروع من القائمة أو اكتب اسمه، لا الاثنين";
        public const string ProposedManagerBoth = "اختر منسق المشروع المقترح من القائمة أو اكتب اسمه، لا الاثنين";
        public const string OutsideManagerSuffix = "(من خارج النظام)";

        /// <summary>موظف (معرّف > 0) أو اسم من خارج النظام؛ الفارغ ليس اختياراً</summary>
        public static (int? UserId, string? Name) ManagerChoice(int? userId, string? name) =>
            (userId is > 0 ? userId : null, Clean(name));

        /// <summary>منسق المشروع مستلماً للإشعارات: الموظف فقط (المدير من خارج النظام بلا حساب)</summary>
        public static int[] ManagerRecipients(StudyProject project) => project.ManagerUserId is int id ? [id] : [];

        /// <summary>اسم المدير للعرض: الموظف، وإلا الاسم من خارج النظام</summary>
        public static string ManagerDisplay(string? employeeName, string? outsideName) => employeeName ?? outsideName ?? string.Empty;

        /// <summary>سطر سجل النشاط إن تغيّر المدير (موظف أو اسم من خارج النظام)، وإلا null</summary>
        public static string? ManagerChange(int? oldUserId, string? oldName, int? newUserId, string? newName, string? newEmployeeName)
        {
            if (oldUserId == newUserId && oldName == newName) return null;
            if (newUserId != null) return $"منسق المشروع: {newEmployeeName ?? "#" + newUserId}";
            return newName == null ? null : $"منسق المشروع: {newName} {OutsideManagerSuffix}";
        }

        /// <summary>
        /// رقم كتاب أو طلب يُكتب يدوياً (رقم الطلب من الديوان المركزي، رقم الصادر، رقم الرد المركزي — لا رقم المتابع، فهو يقبل الرموز):
        /// أحرف (عربية أو لاتينية) وأرقام، ويُسمح بالمسافة والشرطة - والخط المائل / فاصلاً، مع حرف أو رقم واحد على الأقل
        /// (طلب المستخدم 2026-11-29). فارغ = صالح (الإلزام قاعدة منفصلة).
        /// </summary>
        public static bool IsLettersAndDigits(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return true;
            var text = value.Trim();
            return text.All(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '/') && text.Any(char.IsLetterOrDigit);
        }

        public const string LettersAndDigitsHint = "يقبل الأحرف والأرقام فقط (ويُسمح بالمسافة والشرطة - والخط المائل /)";

        /// <summary>رقم الطلب الشفهي إلى أن يصل كتابه الرسمي: يُحفظ في الطلب ويدخل في كود المشروع (قرار المستخدم 2026-11-29)</summary>
        public const string VerbalRequestNumber = "XXX";

        /// <summary>الرقم المؤقت محجوز للطلب الشفهي، فلا يُقبل رقماً رسمياً (بأي حالة أحرف)</summary>
        public static bool IsVerbalPlaceholder(string? number) =>
            string.Equals(number?.Trim(), VerbalRequestNumber, StringComparison.OrdinalIgnoreCase);

        public static (int Page, int PageSize) NormalizePaging(int page, int pageSize) =>
            (Math.Max(1, page), Math.Clamp(pageSize <= 0 ? 20 : pageSize, 1, MaxPageSize));

        // ════════════════════ الحدود ════════════════════

        /// <summary>null = كل الفروع (نظرة المؤسسة)، وإلا فرع المستخدم (0 = بلا فرع → لا نتائج)</summary>
        public static int? BranchLimit(Viewer viewer) => StructureScope.BranchOf(viewer);

        public static bool InScope(Viewer viewer, int branchId) => StructureScope.Includes(viewer, branchId);

        public static void EnsureInScope(Viewer viewer, int branchId) =>
            StructureScope.EnsureIncludes(viewer, branchId, OutOfScope);

        public static void Require(Viewer viewer, string permission, string message = "لا تملك صلاحية تنفيذ هذا الإجراء")
        {
            if (!viewer.Has(permission)) throw new UnauthorizedAccessException(message);
        }

        public static bool Can(Viewer viewer, string permission, int branchId) => viewer.Has(permission) && InScope(viewer, branchId);

        /// <summary>
        /// موظف نشط من فرع الدراسة (منسق المشروع المقترح، منسق المشروع، المهندسون) — يطابق قائمة StudyLookups/Employees.
        /// who: «منسق المشروع» / «أحد المهندسين»…
        /// </summary>
        public static void EnsureBranchEmployee(User? user, int branchId, string who)
        {
            if (user is not { IsActive: true }) throw new KeyNotFoundException($"{who} غير موجود أو غير نشط");
            if (user.BranchId != branchId) throw new InvalidOperationException($"{who} ليس من موظفي فرع الدراسة");
        }

        /// <summary>المستخدم في القسم نفسه (مدير النظام بلا حدّ)</summary>
        public static bool InDepartment(Viewer viewer, int? departmentId) =>
            viewer.IsSuperAdmin || (departmentId != null && viewer.User.DepartmentId == departmentId);

        /// <summary>
        /// مهام المرحلة (إنشاء/تعديل/حذف) يديرها القسم المسؤول عن المرحلة فقط؛ مدير النظام مستثنى.
        /// مرحلة بلا قسم مسؤول (مراحل المستندات) لا يديرها غيره. تحديث الإنجاز لا يتأثر (يحدّثه من كُلِّف).
        /// وفوقها قاعدة المسار CanManagePlan.
        /// </summary>
        public static bool CanManageStageTasks(Viewer viewer, int? responsibleDepartmentId) =>
            InDepartment(viewer, responsibleDepartmentId);

        public static void EnsureCanManageStageTasks(Viewer viewer, ProjectStage stage)
        {
            if (!CanManageStageTasks(viewer, stage.ResponsibleDepartmentId))
                throw new UnauthorizedAccessException("مهام هذه المرحلة يديرها القسم المسؤول عنها");
        }

        /// <summary>
        /// خطة المشروع بحسب مساره (قرار المستخدم 2026-12-01): مراحله (إضافة، تعديل، ترتيب، حذف، إغلاق، إعادة فتح) ومهامه
        /// (إضافة، تعديل، حذف). مشروع الفرع الجغرافي يديره قسم التنسيق والارتباط وحده، ومشروع المركزية لا يديره التنسيق والارتباط
        /// وإن ملك الصلاحية. coordinationDepartments = أقسام التنسيق في فرع المشروع (StudyKit.CoordinationDepartmentsAsync).
        /// مدير النظام مستثنى، وتحديث نسبة إنجاز المهمة لا يتأثر (يحدّثه من أُسندت إليه).
        /// </summary>
        public static bool CanManagePlan(Viewer viewer, StudyTrack track, IReadOnlySet<int> coordinationDepartments)
        {
            if (viewer.IsSuperAdmin) return true;
            var inCoordination = viewer.User.DepartmentId is int department && coordinationDepartments.Contains(department);
            return track == StudyTrack.Coordination ? inCoordination : !inCoordination;
        }

        /// <summary>
        /// من يدير مراحل المشروع ومهامها الآن: Work = مراحل العمل (قاعدة المسار CanManagePlan، وقسم ضبط الجودة ليس منهم)،
        /// Quality = مراحل خطوة ضبط الجودة (قسم ضبط الجودة وحده). مدير النظام الاثنان.
        /// </summary>
        public sealed record PlanAccess(bool Work, bool Quality);

        public static PlanAccess PlanAccessOf(Viewer viewer, StudyTrack track, IReadOnlySet<int> coordinationDepartments,
            IReadOnlySet<int> qualityDepartments)
        {
            if (viewer.IsSuperAdmin) return new(true, true);
            var inQuality = viewer.User.DepartmentId is int department && qualityDepartments.Contains(department);
            return new(CanManagePlan(viewer, track, coordinationDepartments) && !inQuality, inQuality);
        }

        /// <summary>
        /// المرحلة (ومهامها) تُدار الآن: مرحلة العمل في خطوة العمل لمن يدير خطة المشروع، ومرحلة الجودة في خطوة الجودة لقسمها؛
        /// بعد اعتماد الجودة (والجدول الزمني لتنفيذ المشروع بعده) لا شيء (رفض تسليم المشروع يعيده إلى خطوة العمل)
        /// </summary>
        public static bool CanManageStage(PlanAccess access, StudyQualityPhase phase, bool qualityStage) =>
            qualityStage
                ? access.Quality && phase == StudyQualityPhase.QualityControl
                : access.Work && phase == StudyQualityPhase.Execution;

        /// <summary>
        /// الخطوة كما تراها إدارة المراحل: بعد اعتماد ضبط الجودة وقبل توقيع رئيس الفرع (الخطوة 2 مع QualityApprovedAt) تُعامل
        /// كاعتماد (لا تُدار المراحل والمهام)؛ رفض رئيس الفرع يمسح الاعتماد فتعود للجودة. مصدر واحد للمراحل والمهام وأعلامها.
        /// </summary>
        public static StudyQualityPhase StagePhase(StudyQualityPhase phase, DateTime? qualityApprovedAt) =>
            phase == StudyQualityPhase.QualityControl && qualityApprovedAt != null ? StudyQualityPhase.QualityApproved : phase;

        public static StudyQualityPhase StagePhase(StudyProject project) => StagePhase(project.QualityPhase, project.QualityApprovedAt);

        /// <summary>اعتمده ضبط الجودة وينتظر توقيع رئيس الفرع</summary>
        public static bool AwaitingBranchHeadQuality(StudyProject project) =>
            project.QualityPhase == StudyQualityPhase.QualityControl && project.QualityApprovedAt != null;

        public const string AwaitingBranchHeadQualityMessage = "اعتمد ضبط الجودة المشروع وهو بانتظار توقيع رئيس الفرع — لا تُعدَّل مراحله ومهامه حتى يوقّع أو يعيده";

        /// <summary>نوع المرحلة التي تُضاف الآن بحسب الخطوة: مرحلة عمل، أو مرحلة جودة، أو null (اعتمدت الجودة — لا إضافة)</summary>
        public static bool? NewStageIsQuality(StudyQualityPhase phase) => phase switch
        {
            StudyQualityPhase.Execution => false,
            StudyQualityPhase.QualityControl => true,
            _ => null
        };

        /// <summary>400 حين لا تسمح خطوة المشروع بإدارة هذا النوع من المراحل (قبل فحص الشخص)</summary>
        public static void EnsurePhaseAllows(StudyQualityPhase phase, bool qualityStage)
        {
            if (phase >= StudyQualityPhase.QualityApproved)
                throw new InvalidOperationException("اعتمد ضبط الجودة المشروع — لا تُعدَّل مراحله ومهامه");
            if (qualityStage && phase != StudyQualityPhase.QualityControl)
                throw new InvalidOperationException("مراحل ضبط الجودة تُدار والمشروع عنده — أحِله إلى ضبط الجودة أولاً");
            if (!qualityStage && phase != StudyQualityPhase.Execution)
                throw new InvalidOperationException("المشروع عند ضبط الجودة — مراحل العمل مقفلة حتى يعيده أو يعتمده");
        }

        public static string PlanManagerOnly(StudyTrack track, bool qualityStage = false) =>
            qualityStage ? "مراحل ضبط الجودة ومهامها يديرها قسم ضبط الجودة وحده"
            : track == StudyTrack.Coordination ? "مراحل مشروع الفرع الجغرافي ومهامه يديرها قسم التنسيق والارتباط وحده"
            : "مراحل مشروع المركزية ومهامه تديرها إدارة المشاريع والأقسام المسؤولة — لا التنسيق والارتباط ولا ضبط الجودة";

        /// <summary>
        /// مراحل المستندات بترتيب السلسلة: تُنشأ مغلقة مع المشروع، ولا تُعدَّل ولا تُحذف ولا يُعاد فتحها
        /// (لا أنواع مراحل ثابتة بعد 2026-12-01 — مراحل العمل يضيفها من يدير الخطة)
        /// </summary>
        public static readonly StudyLinkedDocument[] DocumentStages =
        [
            StudyLinkedDocument.Request, StudyLinkedDocument.Assignment, StudyLinkedDocument.Response,
            StudyLinkedDocument.Diwan, StudyLinkedDocument.StartOrder
        ];

        public static void EnsureWorkStage(ProjectStage stage, string action)
        {
            if (stage.LinkedDocument != StudyLinkedDocument.None)
                throw new InvalidOperationException($"مرحلة المستند («{stage.Name}») تُقرأ من المستند المعتمد — لا {action}");
        }

        // ════════════════════ حالات المستند ════════════════════

        /// <summary>يُعدَّل المستند وهو مسودة أو بعد رفضه (التعديل يعيده مسودة)</summary>
        public static bool IsEditable(StudyDocumentStatus status) =>
            status is StudyDocumentStatus.Draft or StudyDocumentStatus.Rejected;

        public static void EnsureEditable(StudyDocumentStatus status)
        {
            if (!IsEditable(status))
                throw new InvalidOperationException("لا يُعدَّل المستند إلا وهو مسودة أو بعد رفضه");
        }

        public static void EnsureDraftForDelete(StudyDocumentStatus status)
        {
            if (status != StudyDocumentStatus.Draft)
                throw new InvalidOperationException("لا يُحذف إلا المستند الذي ما زال مسودة — المستند الرسمي يُلغى ولا يُحذف");
        }

        public static void EnsureApproved(StudyDocumentStatus status, string what)
        {
            if (status != StudyDocumentStatus.Approved)
                throw new InvalidOperationException($"{what} لم يُعتمد بعد");
        }

        // ════════════════════ الترقيم ════════════════════

        /// <summary>بادئة رقم إشعار الرد — مؤقتة حتى تصل ترويسة النموذج الورقي (تغييرها هنا فقط يغيّر الأرقام الجديدة)</summary>
        public const string ResponseNumberPrefix = "RSP";

        public static string NumberPrefix(StudyDocumentType type) => type switch
        {
            StudyDocumentType.Request => "REQ",
            StudyDocumentType.Assignment => "IPA",
            StudyDocumentType.Response => ResponseNumberPrefix,
            StudyDocumentType.StartOrder => "PIO",
            StudyDocumentType.DesignApproval => "CDA",
            StudyDocumentType.Diwan => "DWN",
            _ => "DOC"
        };

        /// <summary>IPA-26-0001: النوع - آخر رقمين من السنة - الرقم المتسلسل</summary>
        public static string FormatNumber(StudyDocumentType type, int year, int number) =>
            $"{NumberPrefix(type)}-{year % 100:D2}-{number:D4}";

        /// <summary>التاريخ الهجري (أم القرى) للطباعة بقاعدة طباعة الإجازة نفسها: yyyy/MM/dd</summary>
        public static string Hijri(DateTime date)
        {
            var calendar = new System.Globalization.UmAlQuraCalendar();
            var shifted = date.Date.AddDays(Vacations.VacationRules.HijriDayOffset);
            return $"{calendar.GetYear(shifted):D4}/{calendar.GetMonth(shifted):D2}/{calendar.GetDayOfMonth(shifted):D2}";
        }

        public static string VersionLabel(int versionNumber) => $"Draft-{versionNumber}";

        // ════════════════════ كود المشروع ════════════════════

        /// <summary>
        /// رمز فرع الدراسة-سنة التكليف أو الإحالة (رقمان)-نوع العمل (N/R/RN)-رقم الطلب-رقم أرشيف ديوان الإدارة.
        /// يُولَّد في التكليف (المركزية) أو عند الإحالة إلى الفرع الجغرافي. رقم الأرشيف من الطلب وإلا المدخل الآن.
        /// </summary>
        public static string FormatProjectCode(StudyRequest request, DateTime date, string? adminArchiveNumber)
        {
            var prefix = ProjectCodePrefix(request, date);
            var archiveNumber = Clean(request.AdminArchiveNumber) ?? Clean(adminArchiveNumber)
                ?? throw new InvalidOperationException("رقم أرشيف ديوان الإدارة مطلوب لتوليد كود المشروع");
            if (archiveNumber.Length > 50)
                throw new InvalidOperationException("رقم أرشيف ديوان الإدارة لا يتجاوز 50 حرفاً");
            return prefix + archiveNumber;
        }

        /// <summary>رقم الأرشيف داخل كود مولّد بالتاريخ المحفوظ؛ null إن لم يطابق الكود الصيغة</summary>
        public static string? ArchiveNumberFromCode(StudyRequest request, DateTime savedDate, string? code)
        {
            if (string.IsNullOrEmpty(code) || savedDate == default || Clean(request.RequestNumber) == null
                || !Enum.IsDefined(request.WorkType))
                return null;
            var prefix = ProjectCodePrefix(request, savedDate);
            return code.StartsWith(prefix, StringComparison.Ordinal) ? Clean(code[prefix.Length..]) : null;
        }

        /// <summary>
        /// كود مولّد بعد تسجيل الرقم الرسمي لطلب شفهي: يُستبدل مقطع رقم الطلب وحده ويبقى الفرع والسنة ونوع العمل ورقم الأرشيف.
        /// السنة تُقرأ من الكود (لا من تاريخ قد يكون عُدّل). null إن لم يطابق الكود صيغة التوليد برقم الطلب الحالي (كود كُتب يدوياً).
        /// </summary>
        public static string? CodeWithRequestNumber(StudyRequest request, string? code, string newRequestNumber)
        {
            var current = Clean(request.RequestNumber);
            if (string.IsNullOrEmpty(code) || current == null || request.StudyBranch == null || WorkCode(request.WorkType) is not string work)
                return null;
            var head = request.StudyBranch.Code.ToString(System.Globalization.CultureInfo.InvariantCulture) + "-";
            var middle = $"-{work}-{current}-";
            var archiveStart = head.Length + 2 + middle.Length;
            if (code.Length <= archiveStart || !code.StartsWith(head, StringComparison.Ordinal)
                || !char.IsAsciiDigit(code[head.Length]) || !char.IsAsciiDigit(code[head.Length + 1])
                || string.CompareOrdinal(code, head.Length + 2, middle, 0, middle.Length) != 0)
                return null;
            return $"{head}{code.Substring(head.Length, 2)}-{work}-{newRequestNumber}-{code[archiveStart..]}";
        }

        private static string? WorkCode(StudyWorkType type) => type switch
        {
            StudyWorkType.Construction => "N",
            StudyWorkType.MaintenanceAndRestoration => "R",
            StudyWorkType.ConstructionAndMaintenanceAndRestoration => "RN",
            _ => null
        };

        private static string ProjectCodePrefix(StudyRequest request, DateTime date)
        {
            if (date == default)
                throw new InvalidOperationException("تاريخ التكليف أو الإحالة مطلوب لتوليد كود المشروع");
            var branchCode = request.StudyBranch?.Code
                ?? throw new InvalidOperationException("فرع الدراسة غير محدد في الطلب — لا يُولَّد كود المشروع");
            var requestNumber = Clean(request.RequestNumber)
                ?? throw new InvalidOperationException("رقم طلب الدراسة مطلوب لتوليد كود المشروع");
            var workCode = WorkCode(request.WorkType)
                ?? throw new InvalidOperationException("نوع العمل في طلب الدراسة غير صالح لتوليد كود المشروع");
            return string.Create(System.Globalization.CultureInfo.InvariantCulture,
                $"{branchCode}-{date:yy}-{workCode}-{requestNumber}-");
        }

        // ════════════════════ مسار فرع الدراسة ════════════════════

        /// <summary>مسار الدراسة من فرع الدراسة في طلبها (يجب أن يكون محمَّلاً)</summary>
        public static StudyTrack TrackOf(StudyRequest request) =>
            request.StudyBranch?.Track ?? throw new InvalidOperationException("فرع الدراسة غير محمَّل مع الطلب");

        /// <summary>
        /// دراسة فرع جغرافي (مسار التنسيق): السلسلة نفسها (تكليف ← رد ← ديوان ← أمر بدء ← مشروع)، لكن قسم الدراسات في الفرع
        /// الجغرافي ليس في النظام، فيعبّئ مستنداته قسم التنسيق والارتباط نيابةً عنه (قرار المستخدم 2026-11-29).
        /// </summary>
        public static bool IsRegional(StudyRequest request) => TrackOf(request) == StudyTrack.Coordination;

        public const string RegionalFollowerOnly = "مستندات دراسات الأفرع الجغرافية يعبّئها قسم التنسيق والارتباط نيابةً عن الفرع";

        /// <summary>
        /// مستندات دراسة الفرع الجغرافي بعد التكليف (أمر البدء، المشروع) يعدّلها موظفو القسم المتابع للتكليف،
        /// وهو قسم التنسيق والارتباط (يُفحص عند إنشاء التكليف). التكليف نفسه تصدره إدارة المشاريع بلا هذا القيد
        /// (قرار المستخدم 2026-12-01). المركزية بلا هذا القيد؛ مدير النظام مستثنى.
        /// </summary>
        public static bool RegionalFollowerOk(Viewer viewer, StudyAssignment assignment) =>
            !IsRegional(assignment.Request) || InDepartment(viewer, assignment.FollowingDepartmentId);

        /// <summary>
        /// إصدار التكليف الداخلي وأمر البدء (إنشاء، تعديل، إرسال، حذف المسودة) وإنشاء المشروع فوق صلاحياتها: في دراسة المركزية لا يتولاها
        /// قسم التنسيق والارتباط وإن ملك الصلاحية، لأنه يتابع دراسات الأفرع الجغرافية وحدها (قرار المستخدم 2026-12-09: التكليف، ثم أمر البدء، ثم المشروع).
        /// الفرع الجغرافي بلا هذا القيد (أمر بدئه للتنسيق أصلاً)؛ مدير النظام مستثنى. coordinationDepartments = StudyKit.CoordinationDepartmentsAsync.
        /// </summary>
        public static bool CanIssueCentralDocument(Viewer viewer, StudyTrack track, IReadOnlySet<int> coordinationDepartments) =>
            viewer.IsSuperAdmin || track == StudyTrack.Coordination
            || !(viewer.User.DepartmentId is int department && coordinationDepartments.Contains(department));

        public const string CentralAssignmentNotCoordination =
            "التكليف الداخلي لدراسة المركزية تصدره إدارة المشاريع، لا قسم التنسيق والارتباط (فهو يتابع دراسات الأفرع الجغرافية)";

        public const string CentralProjectNotCoordination =
            "مشروع دراسة المركزية تنشئه إدارة المشاريع، لا قسم التنسيق والارتباط (فهو يتابع دراسات الأفرع الجغرافية)";

        public const string CentralStartOrderNotCoordination =
            "أمر البدء لدراسة المركزية تصدره إدارة المشاريع، لا قسم التنسيق والارتباط (فهو يتابع دراسات الأفرع الجغرافية)";

        public static void EnsureRegionalFollower(Viewer viewer, StudyAssignment assignment)
        {
            if (!RegionalFollowerOk(viewer, assignment)) throw new UnauthorizedAccessException(RegionalFollowerOnly);
        }

        // ════════════════════ التواقيع ════════════════════

        /// <summary>
        /// الصفات المطلوبة بالترتيب لكل مستند يُعتمد (الطلب يُسجَّل مباشرة بلا تواقيع).
        /// تسليم المشروع (Project): سطور قديمة فقط — منذ 2026-12-10 يُسلَّم بتأكيد واحد (ConfirmStudyProjectHandover) ولا تُنشأ له سطور؛
        /// تبقى الصفات ليُقرأ ما وُقّع قبلها (المركزية إدارة المشاريع ثم رئيس الفرع، والجغرافي التنسيق والارتباط ثم إدارة المشاريع ثم رئيس الفرع).
        /// </summary>
        public static IReadOnlyList<StudySignerRole> RequiredSigners(StudyEntityType owner, StudyTrack track = StudyTrack.Full) => owner switch
        {
            StudyEntityType.Assignment => [StudySignerRole.BranchHead],
            // الرد: القسم المتابع ثم التخطيط وإدارة المشاريع ثم رئيس الفرع قبل إرساله للديوان (قرار المستخدم 2026-12-10)
            StudyEntityType.Response => [StudySignerRole.FollowingDepartment, StudySignerRole.PlanningAndProjects, StudySignerRole.BranchHead],
            // أمر البدء: رئيس الفرع وحده (قرار المستخدم 2026-11-29 — أُلغي توقيع رئيس القسم المختص، ويبقى القسم المختص حقلاً في بياناته)
            StudyEntityType.StartOrder => [StudySignerRole.BranchHead],
            StudyEntityType.DesignApproval => [StudySignerRole.SendingDepartment, StudySignerRole.DesignManagement, StudySignerRole.QualityControl],
            // ضبط الجودة اعتمد خطوته قبلُ فلا يوقّع التسليم (2026-12-01)؛ وإدارة المشاريع توقّع الجغرافي أيضاً قبل رئيس الفرع (2026-12-05)
            StudyEntityType.Project when track == StudyTrack.Coordination =>
                [StudySignerRole.Coordination, StudySignerRole.ProjectManagement, StudySignerRole.BranchHead],
            StudyEntityType.Project => [StudySignerRole.ProjectManagement, StudySignerRole.BranchHead],
            StudyEntityType.DiwanTransaction => [StudySignerRole.BranchHead],
            // الجدول الزمني لتنفيذ المشروع (قرار المستخدم 2026-12-10): المركزية = إدارة التصميم ثم إدارة المشاريع ثم رئيس الفرع،
            // والفرع الجغرافي = ضبط الجودة ثم التنسيق والارتباط ثم إدارة المشاريع ثم رئيس الفرع (بلا إدارة التصميم)
            StudyEntityType.ExecutionSchedule when track == StudyTrack.Coordination =>
                [StudySignerRole.QualityControl, StudySignerRole.Coordination, StudySignerRole.ProjectManagement, StudySignerRole.BranchHead],
            StudyEntityType.ExecutionSchedule => [StudySignerRole.DesignManagement, StudySignerRole.ProjectManagement, StudySignerRole.BranchHead],
            // اعتماد ضبط الجودة (قرار المستخدم 2026-12-12، المساران): قسم الجودة يعتمد (سطره يُوقَّع مع QualityApprove) ثم رئيس الفرع
            StudyEntityType.QualityApproval => [StudySignerRole.QualityControl, StudySignerRole.BranchHead],
            _ => []
        };

        /// <summary>سطور التوقيع المعلّقة لمستند (مرتبة)</summary>
        public static List<StudyApproval> BuildApprovalRows(StudyEntityType owner, int ownerId, StudyTrack track = StudyTrack.Full) =>
            RequiredSigners(owner, track).Select((role, i) =>
            {
                var row = new StudyApproval { SignerRole = role, SortOrder = i + 1, Decision = StudyDecision.Pending };
                switch (owner)
                {
                    case StudyEntityType.Assignment: row.AssignmentId = ownerId; break;
                    case StudyEntityType.Response: row.ResponseId = ownerId; break;
                    case StudyEntityType.StartOrder: row.StartOrderId = ownerId; break;
                    case StudyEntityType.DesignApproval: row.DesignApprovalId = ownerId; break;
                    case StudyEntityType.Project: row.ProjectId = ownerId; break;
                    case StudyEntityType.DiwanTransaction: row.DiwanTransactionId = ownerId; break;
                    case StudyEntityType.ExecutionSchedule: row.ScheduleProjectId = ownerId; break;
                    case StudyEntityType.QualityApproval: row.QualityProjectId = ownerId; break;
                    default: throw new ArgumentException("هذا السجل لا يُعتمد بالتواقيع", nameof(owner));
                }
                return row;
            }).ToList();

        /// <summary>صلاحية التوقيع لكل صفة — حدّها في وصفها (AppPermissions)</summary>
        public static string SignPermission(StudySignerRole role) => role switch
        {
            StudySignerRole.FollowingDepartment => "SignStudyAsFollowingDepartment",
            StudySignerRole.PlanningAndProjects => "SignStudyAsPlanning",
            // صفة قديمة لسطور أوامر بدء موقّعة قبل 2026-11-29 فقط؛ حُذفت صلاحيتها فلا يحملها أحد
            StudySignerRole.CompetentDepartmentHead => "SignStudyAsCompetentDepartment",
            StudySignerRole.BranchHead => "SignStudyAsBranchHead",
            StudySignerRole.SendingDepartment => "SignStudyAsSendingDepartment",
            StudySignerRole.DesignManagement => "SignStudyAsDesignManagement",
            StudySignerRole.QualityControl => "SignStudyAsQualityControl",
            StudySignerRole.ProjectManagement => "SignStudyAsProjectManagement",
            StudySignerRole.Coordination => "SignStudyAsCoordination",
            _ => throw new ArgumentOutOfRangeException(nameof(role))
        };

        /// <summary>صفات يحدّها قسم المستند (القسم المتابع/المختص/المرسل)، والباقي يحدّه فرع الدراسة</summary>
        public static bool IsDepartmentRole(StudySignerRole role) =>
            role is StudySignerRole.FollowingDepartment or StudySignerRole.CompetentDepartmentHead or StudySignerRole.SendingDepartment;

        public static bool IsPositive(StudyDecision decision) =>
            decision is StudyDecision.Approved or StudyDecision.ApprovedWithNotes;

        // ════════════════════ نسب التقدم (تُحسب ولا تُخزَّن) ════════════════════

        /// <summary>متوسط موزون؛ إن كانت كل الأوزان صفراً فمتوسط بسيط</summary>
        public static decimal Weighted(IEnumerable<(decimal Value, decimal Weight)> items)
        {
            var list = items.ToList();
            if (list.Count == 0) return 0;
            var totalWeight = list.Sum(x => x.Weight);
            var value = totalWeight > 0
                ? list.Sum(x => x.Value * x.Weight) / totalWeight
                : list.Average(x => x.Value);
            return Math.Round(Math.Clamp(value, 0, 100), 1);
        }

        /// <summary>مجموع أوزان مراحل العمل في إصدار المشروع، أو مهام المرحلة، لا يتجاوز 100% (طلب الواجهة 2026-12-20)</summary>
        public const decimal MaxWeightTotal = 100;

        /// <summary>
        /// يرفض وزناً يجعل المجموع فوق 100%. يُفحص فقط إن زاد الوزن عن قيمته السابقة (<paramref name="oldWeight"/>)، فبيانات
        /// سابقة تجاوزت الحد تبقى قابلة للتعديل والإنقاص.
        /// </summary>
        public static void EnsureWeightTotal(IEnumerable<decimal> others, decimal weight, decimal oldWeight, string what)
        {
            if (weight <= oldWeight) return;
            var used = others.Sum();
            if (used + weight > MaxWeightTotal)
                throw new InvalidOperationException(
                    $"مجموع أوزان {what} لا يتجاوز 100% — المستخدَم {used:0.##}%، والمتاح {Math.Max(0, MaxWeightTotal - used):0.##}%");
        }

        public const string StageWeightsName = "مراحل المشروع";
        public const string TaskWeightsName = "مهام المرحلة";

        public static decimal StageProgress(ProjectStage stage) =>
            stage.Status == StudyStageStatus.Closed ? 100 : Weighted(stage.Tasks.Select(t => (t.Progress, t.Weight)));

        /// <summary>
        /// نسبة المشروع من مراحل العمل وحدها (قرار المستخدم 2026-12-01): مراحل المستندات سجلّ لما سبق المشروع، مغلقة منذ إنشائه،
        /// فلو دخلت لظهر المشروع الجديد مكتملاً. ومن مراحل الإصدار الحالي وحدها (2026-12-26): مراحل V1 المغلقة لا تجعل V2 يبدأ
        /// من 100%. بلا مراحل عمل = 0.
        /// </summary>
        public static decimal ProjectProgress(IEnumerable<ProjectStage> stages, int projectVersion) =>
            Weighted(stages.Where(s => InCurrentVersion(s, projectVersion)).Select(s => (StageProgress(s), s.Weight)));

        /// <summary>مرحلة (عمل أو جودة، لا مستند) من الإصدار المعطى للمشروع: أُضيفت فيه أو أُعيد فتحها فيه</summary>
        public static bool InCurrentVersion(ProjectStage stage, int projectVersion) =>
            stage.LinkedDocument == StudyLinkedDocument.None && stage.ProjectVersion == projectVersion;

        /// <summary>سبب منع الإحالة إلى ضبط الجودة من مراحل المشروع: لا مرحلة عمل في الإصدار الحالي، أو مرحلة عمل غير مغلقة؛ أو null</summary>
        public static string? ReferProblem(IReadOnlyCollection<ProjectStage> stages, int projectVersion)
        {
            var work = stages.Where(s => !s.IsQualityControl).ToList();
            if (!work.Any(s => InCurrentVersion(s, projectVersion)))
                return projectVersion > 1
                    ? $"لا مراحل عمل في الإصدار V{projectVersion} — أضف مرحلة أو أعد فتح مرحلة سابقة وأغلقها قبل الإحالة إلى ضبط الجودة"
                    : "لا مراحل عمل في المشروع — أضفها وأغلقها قبل الإحالة إلى ضبط الجودة";
            return work.Any(s => s.Status != StudyStageStatus.Closed) ? "أغلق كل مراحل العمل قبل الإحالة إلى ضبط الجودة" : null;
        }

        /// <summary>يُرسَل المشروع للتسليم حين تُغلق كل مراحله وفيها مرحلة عمل واحدة على الأقل</summary>
        public static bool ReadyForCompletion(IReadOnlyCollection<(StudyLinkedDocument Document, StudyStageStatus Status)> stages) =>
            stages.Any(s => s.Document == StudyLinkedDocument.None) && stages.All(s => s.Status == StudyStageStatus.Closed);

        // ════════════════════ الأسماء العربية ════════════════════

        public static string Name(StudyDocumentStatus s) => s switch
        {
            StudyDocumentStatus.Draft => "مسودة",
            StudyDocumentStatus.PendingApproval => "بانتظار الاعتماد",
            StudyDocumentStatus.Approved => "معتمد",
            StudyDocumentStatus.Rejected => "مرفوض",
            StudyDocumentStatus.Cancelled => "ملغى",
            _ => s.ToString()
        };

        public static string Name(StudyDiwanDecision s) => s == StudyDiwanDecision.Approved ? "موافقة" : "رفض";

        public static string Name(StudyDiwanStage s) => s switch
        {
            StudyDiwanStage.Registering => "لدى الديوان",
            StudyDiwanStage.AtBranchHead => "بانتظار رئيس الفرع",
            StudyDiwanStage.ReturnedToDiwan => "معادة إلى الديوان للتصحيح",
            StudyDiwanStage.CentralApproved => "موافقة مركزية",
            StudyDiwanStage.CentralRejected => "رفض مركزي — بانتظار مدير المشاريع",
            StudyDiwanStage.PlanningRevision => "تعديل تخطيطي لدى مدير المشاريع",
            StudyDiwanStage.TechnicalRevision => "تعديل فني لدى القسم المتابع",
            StudyDiwanStage.ReadyToResend => "جاهزة لصادر جديد",
            StudyDiwanStage.Cancelled => "ملغاة",
            _ => s.ToString()
        };

        public static string Name(StudyDiwanRevision s) => s == StudyDiwanRevision.Planning ? "تعديل تخطيطي" : "تعديل فني";

        /// <summary>الحالة العامة لكل مرحلة من مراحل معاملة الديوان (Status يبقى كباقي المستندات للبحث والسلسلة)</summary>
        public static StudyDocumentStatus StatusOf(StudyDiwanStage stage) => stage switch
        {
            StudyDiwanStage.Registering => StudyDocumentStatus.Draft,
            StudyDiwanStage.AtBranchHead => StudyDocumentStatus.PendingApproval,
            StudyDiwanStage.CentralApproved => StudyDocumentStatus.Approved,
            StudyDiwanStage.Cancelled => StudyDocumentStatus.Cancelled,
            _ => StudyDocumentStatus.Rejected
        };

        /// <summary>مراحل يعمل فيها موظف الديوان على المعاملة (التعديل والمرفقات)</summary>
        public static bool AtDiwan(StudyDiwanStage stage) =>
            stage is StudyDiwanStage.Registering or StudyDiwanStage.ReturnedToDiwan or StudyDiwanStage.ReadyToResend;

        /// <summary>الرد قيد التعديل بعد رفض مركزي (تخطيطي أو فني)</summary>
        public static bool InDiwanRevision(StudyDiwanStage stage) =>
            stage is StudyDiwanStage.PlanningRevision or StudyDiwanStage.TechnicalRevision;

        /// <summary>آخر جولة مغلقة (آخر إحالة من رئيس الفرع)، أو لا شيء قبل أول إحالة</summary>
        public static StudyDiwanRound? LastRound(StudyDiwanTransaction t) =>
            t.Rounds.OrderBy(r => r.RoundNumber).LastOrDefault();

        /// <summary>جولة الرفض المركزي التي يُعدَّل الرد بسببها الآن (أثناء التعديل التخطيطي أو الفني فقط)</summary>
        public static StudyDiwanRound? RevisionRound(StudyDiwanTransaction? t) =>
            t != null && InDiwanRevision(t.Stage) ? LastRound(t) : null;

        public static string Name(StudyUrgency s) => s == StudyUrgency.Urgent ? "مستعجل" : "عادي";

        public static string Name(StudyWorkType s) => s switch
        {
            StudyWorkType.Construction => "إنشاء",
            StudyWorkType.MaintenanceAndRestoration => "صيانة وترميم",
            StudyWorkType.ConstructionAndMaintenanceAndRestoration => "إنشاء جديد / صيانة وترميم",
            _ => s.ToString()
        };

        public static string Name(StudyPriority s) => s switch
        {
            StudyPriority.TopSecretUrgent => "عاجل جداً وسري",
            StudyPriority.Urgent => "عاجل وسري",
            _ => "عادي وسري"
        };

        public static string Name(StudyRecommendation s) => s switch
        {
            StudyRecommendation.Accept => "قبول",
            StudyRecommendation.Modify => "تعديل",
            _ => "غير متاح"
        };

        public static string Name(StudyBuildingType s) => s switch
        {
            StudyBuildingType.Rehabilitation => "إعادة تأهيل",
            StudyBuildingType.PartialRehabilitation => "إعادة تأهيل جزئي",
            _ => "إنشاء جديد"
        };

        public static string Name(StudyProjectStatus s) => s switch
        {
            StudyProjectStatus.Running => "جارٍ",
            StudyProjectStatus.Suspended => "معلّق",
            StudyProjectStatus.Completed => "مكتمل",
            StudyProjectStatus.Cancelled => "ملغى",
            _ => s.ToString()
        };

        public static string Name(StudyStageStatus s) => s switch
        {
            StudyStageStatus.NotStarted => "لم تبدأ",
            StudyStageStatus.InProgress => "جارية",
            _ => "مغلقة"
        };

        public static string Name(StudyTaskStatus s) => s switch
        {
            StudyTaskStatus.NotStarted => "لم تبدأ",
            StudyTaskStatus.InProgress => "قيد التنفيذ",
            _ => "منجزة"
        };

        public static string Name(StudyTaskTarget s) => s switch
        {
            StudyTaskTarget.Department => "قسم",
            StudyTaskTarget.Office => "مكتب",
            _ => "موظف"
        };

        public static string Name(DrawingKind s) => s switch
        {
            DrawingKind.Architectural => "معماري",
            DrawingKind.Structural => "إنشائي",
            DrawingKind.Mep => "كهرباء وميكانيك",
            DrawingKind.Interior => "تصميم داخلي",
            DrawingKind.Technical => "تقني",
            _ => s.ToString()
        };

        public static string Name(DrawingStatus s) => s switch
        {
            DrawingStatus.InPreparation => "قيد الإعداد",
            DrawingStatus.PendingReview => "بانتظار المراجعة",
            DrawingStatus.Approved => "معتمد",
            _ => "مرفوض"
        };

        public static string Name(StudyDecision s) => s switch
        {
            StudyDecision.Pending => "بانتظار القرار",
            StudyDecision.Approved => "معتمد",
            StudyDecision.ApprovedWithNotes => "معتمد مع ملاحظات",
            _ => "مرفوض"
        };

        public static string Name(StudySignerRole s) => s switch
        {
            StudySignerRole.FollowingDepartment => "القسم المتابع",
            StudySignerRole.PlanningAndProjects => "التخطيط وإدارة المشاريع",
            StudySignerRole.CompetentDepartmentHead => "رئيس القسم المختص",
            StudySignerRole.BranchHead => "رئيس الفرع",
            StudySignerRole.SendingDepartment => "القسم المرسل",
            StudySignerRole.DesignManagement => "إدارة التصميم",
            StudySignerRole.QualityControl => "ضبط الجودة",
            StudySignerRole.Coordination => "التنسيق والارتباط",
            _ => "إدارة المشاريع"
        };

        public static string Name(StudyTrack s) => s == StudyTrack.Coordination ? "تنسيق ومتابعة (فرع جغرافي)" : "دورة كاملة (المركزية)";

        public static string Name(StudyQualityPhase s) => s switch
        {
            StudyQualityPhase.Execution => "عمل الأقسام",
            StudyQualityPhase.QualityControl => "عند ضبط الجودة",
            StudyQualityPhase.QualityApproved => "اعتمده ضبط الجودة",
            StudyQualityPhase.ScheduleUploaded => "بانتظار الطباعة والأرشفة",
            StudyQualityPhase.Archived => "طُبعت المخططات وأُرشفت — بانتظار تأكيد التسليم",
            _ => s.ToString()
        };

        /// <summary>اسم الخطوة مع اعتماد المخطط: الخطوة 4 قبل اكتمال تواقيعه = بانتظار اعتماده (2026-12-10)</summary>
        public static string Name(StudyQualityPhase s, bool scheduleApproved, bool qualityApproved = false) =>
            s == StudyQualityPhase.ScheduleUploaded && !scheduleApproved ? "بانتظار اعتماد الجدول الزمني لتنفيذ المشروع"
            : s == StudyQualityPhase.QualityControl && qualityApproved ? "اعتمده ضبط الجودة — بانتظار توقيع رئيس الفرع"
            : Name(s);

        public static string Name(StudyScheduleFileKind s) => s switch
        {
            StudyScheduleFileKind.Pdf => "ملف PDF",
            StudyScheduleFileKind.Xml => "ملف XML",
            _ => s.ToString()
        };

        // ════════════════════ إصدارات المشروع المسلَّم (2026-12-20) ════════════════════

        /// <summary>
        /// إعادة فتح المشروع المسلَّم كإصدار جديد: جارٍ في خطوة عمل الأقسام بنهاية مخططة جديدة، ويُمسح اعتماد الجودة السابق لجولة
        /// جديدة (يبقى في السجل وتواقيعه). بيانات الجدول الزمني والطباعة والأرشفة والتسليم تبقى من الإصدار الأول: لا تُعاد.
        /// المراحل تبقى مغلقة ومحسوبة على إصدارها (ProjectStage.ProjectVersion)؛ يضيف من يدير الخطة مراحل جديدة أو يعيد فتح آخر مرحلة.
        /// </summary>
        public static void Reopen(StudyProject p, int version, DateTime plannedEnd, DateTime now)
        {
            p.Version = version;
            p.Status = StudyProjectStatus.Running;
            p.QualityPhase = StudyQualityPhase.Execution;
            p.PlannedEndDate = plannedEnd.Date;
            p.ActualEndDate = null;
            p.QualityApprovedAt = null;
            p.QualityApprovedByUserId = null;
            p.QualitySignatureId = null;
            p.QualityBranchHeadApprovedAt = null;
            p.EndIn14NotifiedAt = p.EndIn3NotifiedAt = null;
            p.UpdatedAt = now;
        }

        /// <summary>إصدار بعد الأول: توقيع رئيس الفرع على اعتماد الجودة يكمل المشروع (الخطوة 5 كما سُلّم، فالمخططات مقفلة من جديد)</summary>
        public static bool CompletesAtQuality(StudyProject p) => p.Version > 1;

        public static void CompleteVersion(StudyProject p, DateTime now)
        {
            p.Status = StudyProjectStatus.Completed;
            p.QualityPhase = StudyQualityPhase.Archived;
            p.ActualEndDate = now.Date;
        }

        /// <summary>اسم مشروع أمر بدء أقدم بلا اسم (2026-12-20): الجهة المستفيدة وفرعيتها والمدينة أو القرية</summary>
        public static string DefaultProjectName(StudyRequest r)
        {
            var parts = new[] { r.MainBeneficiary, r.SubBeneficiary, r.CityOrVillage }.Select(Clean).OfType<string>();
            var name = "دراسة " + string.Join(" — ", parts);
            return name.Length > 200 ? name[..200] : name;
        }

        public static string Name(StudyLinkedDocument s) => s switch
        {
            StudyLinkedDocument.Request => "طلب تجهيز الدراسة",
            StudyLinkedDocument.Assignment => "التكليف الداخلي",
            StudyLinkedDocument.Response => "إشعار الرد",
            StudyLinkedDocument.StartOrder => "أمر البدء",
            StudyLinkedDocument.Diwan => "معاملة الديوان",
            _ => "مرحلة عمل"
        };

        public static string Name(StudyEntityType s) => s switch
        {
            StudyEntityType.Request => "طلب تجهيز دراسة",
            StudyEntityType.Assignment => "تكليف داخلي",
            StudyEntityType.Response => "إشعار رد",
            StudyEntityType.StartOrder => "أمر بدء",
            StudyEntityType.Project => "مشروع",
            StudyEntityType.Stage => "مرحلة",
            StudyEntityType.Task => "مهمة",
            StudyEntityType.Drawing => "مخطط",
            StudyEntityType.Version => "نسخة معمارية",
            StudyEntityType.DesignApproval => "اعتماد مخططات أولي",
            StudyEntityType.Attachment => "مرفق",
            StudyEntityType.ProjectDepartment => "قسم مشارك",
            StudyEntityType.ProjectMember => "عضو فريق",
            StudyEntityType.DiwanTransaction => "معاملة ديوان",
            StudyEntityType.ExecutionSchedule => "الجدول الزمني لتنفيذ المشروع",
            StudyEntityType.QualityApproval => "اعتماد ضبط الجودة",
            _ => s.ToString()
        };

        public static string Name(StudyLogAction s) => s switch
        {
            StudyLogAction.Created => "إنشاء",
            StudyLogAction.Edited => "تعديل",
            StudyLogAction.Submitted => "إرسال للاعتماد",
            StudyLogAction.Approved => "اعتماد",
            StudyLogAction.Rejected => "رفض",
            StudyLogAction.Cancelled => "إلغاء",
            StudyLogAction.Closed => "إغلاق",
            StudyLogAction.Deleted => "حذف",
            StudyLogAction.Reopened => "إعادة فتح",
            StudyLogAction.Reactivated => "إعادة تفعيل",
            StudyLogAction.Downloaded => "تنزيل",
            _ => s.ToString()
        };
    }
}
