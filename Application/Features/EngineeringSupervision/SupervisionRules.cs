using Application.Common;
using Domain.Entities.EngineeringSupervision;
using Domain.Entities.Identity;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision
{
    /// <summary>
    /// المصدر الوحيد لقواعد فرع الإشراف الهندسي: الحدّ (مشاريع فرعه)، متى يُقفل المشروع والعقد، انتقالات الحالة،
    /// وأهلية المقاول. الأسماء العربية للقيم في SupervisionRules.Names.cs.
    /// </summary>
    public static partial class SupervisionRules
    {
        public const string OutOfScope = "هذا السجل خارج حدود فرعك";
        public const int MaxPageSize = 100;

        public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        /// <summary>موعد بوقته كما هو على ساعة الخادم: ما أُرسل بتوقيت UTC يُحوَّل، فلا تُحفظ الزيارة قبل وقتها بثلاث ساعات</summary>
        public static DateTime Local(DateTime value) => value.Kind == DateTimeKind.Utc ? value.ToLocalTime() : value;

        public static (int Page, int PageSize) NormalizePaging(int page, int pageSize) =>
            (Math.Max(1, page), Math.Clamp(pageSize <= 0 ? 20 : pageSize, 1, MaxPageSize));

        // ════════════════════ الحدود ════════════════════

        /// <summary>null = كل الفروع (نظرة المؤسسة)، وإلا فرع المستخدم (0 = بلا فرع ← لا نتائج)</summary>
        public static int? BranchLimit(Viewer viewer) => StructureScope.BranchOf(viewer);

        public static bool InScope(Viewer viewer, int branchId) => StructureScope.Includes(viewer, branchId);

        public static void EnsureInScope(Viewer viewer, int branchId) =>
            StructureScope.EnsureIncludes(viewer, branchId, OutOfScope);

        public static bool Can(Viewer viewer, string permission, int branchId) => viewer.Has(permission) && InScope(viewer, branchId);

        /// <summary>
        /// فرع الإشراف الذي يُنشأ فيه السجل: فرع المستخدم، ومن يتصفح المؤسسة (ولا فرع له عادةً) يختاره.
        /// </summary>
        public static int BranchForNew(Viewer viewer, int? chosen) =>
            viewer.IsOrganizationWide
                ? chosen ?? viewer.User.BranchId ?? throw new InvalidOperationException("اختر فرع الإشراف")
                : viewer.User.BranchId ?? throw new InvalidOperationException("حسابك غير مرتبط بفرع — لا يمكنك العمل في سجلات الإشراف");

        /// <summary>موظف نشط من فرع الإشراف (متابع المشروع) — يطابق قائمة SupervisionLookups/Employees</summary>
        public static void EnsureBranchEmployee(User? user, int branchId, string who)
        {
            if (user is not { IsActive: true }) throw new KeyNotFoundException($"{who} غير موجود أو حسابه غير نشط");
            if (user.BranchId != branchId) throw new InvalidOperationException($"{who} ليس من موظفي فرع الإشراف");
        }

        // ════════════════════ المشروع ════════════════════

        /// <summary>المكتمل والملغى مقفلان: لا تعديل ولا جدول كميات ولا عقد جديد حتى يُعاد إلى «جارٍ»</summary>
        public static bool IsOpen(SupervisionProjectStatus status) =>
            status is SupervisionProjectStatus.Running or SupervisionProjectStatus.Suspended;

        /// <summary>ما يمنع العمل في مشروع مقفل (null = مفتوح)</summary>
        public static string? LockedReason(SupervisionProjectStatus status) =>
            IsOpen(status) ? null : $"المشروع {Name(status)} — أعده إلى «جارٍ» أولاً";

        public static void EnsureOpen(SupervisionProject project)
        {
            if (LockedReason(project.Status) is string reason) throw new InvalidOperationException(reason);
        }

        /// <summary>الانتقالات المسموحة: من المقفل إلى «جارٍ» فقط</summary>
        public static bool CanMove(SupervisionProjectStatus from, SupervisionProjectStatus to) => (from, to) switch
        {
            (SupervisionProjectStatus.Running, SupervisionProjectStatus.Suspended or SupervisionProjectStatus.Completed or SupervisionProjectStatus.Cancelled) => true,
            (SupervisionProjectStatus.Suspended, SupervisionProjectStatus.Running or SupervisionProjectStatus.Cancelled) => true,
            (SupervisionProjectStatus.Completed or SupervisionProjectStatus.Cancelled, SupervisionProjectStatus.Running) => true,
            _ => false
        };

        /// <summary>السبب إلزامي للتعليق والإلغاء وإعادة فتح المقفل؛ والاستئناف بعد تعليق والإكمال بلا سبب</summary>
        public static bool NeedsReason(SupervisionProjectStatus from, SupervisionProjectStatus to) =>
            to is SupervisionProjectStatus.Suspended or SupervisionProjectStatus.Cancelled
            || (to == SupervisionProjectStatus.Running && !IsOpen(from));

        /// <summary>
        /// ما يمنع إكمال المشروع أو إلغاءه (null = لا مانع): عملية تعاقد أو عقد لم ينتهِ أمره. وللإكمال أيضاً عقد واحد على الأقل
        /// نُفّذ (مستلم نهائياً أو مفسوخ، والملغى لا يُحسب)، ولا كفالة ما زالت محجوزة.
        /// </summary>
        public static string? MoveProblem(SupervisionProjectStatus to, int openTenders, int openContracts, int executedContracts, int heldGuarantees)
        {
            if (to is not (SupervisionProjectStatus.Completed or SupervisionProjectStatus.Cancelled)) return null;
            var verb = to == SupervisionProjectStatus.Completed ? "إكماله" : "إلغائه";
            if (openTenders > 0)
                return $"في المشروع عمليات تعاقد لم تنتهِ ({openTenders}) — أكملها إلى توقيع عقدها أو ألغها قبل {verb}";
            if (openContracts > 0)
                return $"في المشروع عقود لم ينتهِ أمرها ({openContracts}) — استلمها نهائياً أو افسخها أو ألغها قبل {verb}";
            if (to == SupervisionProjectStatus.Completed && executedContracts == 0)
                return "ليس في المشروع عقد مستلم نهائياً أو مفسوخ — لا يُكمَل مشروع لم يُنفَّذ فيه عقد، ويُلغى إن صُرف النظر عنه";
            if (to == SupervisionProjectStatus.Completed && heldGuarantees > 0)
                return $"في المشروع كفالات محجوزة ({heldGuarantees}) — قرّر الإفراج عنها أو مصادرتها قبل {verb}";
            return null;
        }

        /// <summary>جارٍ ومضت مدة الإعدادات بلا أي تحديث (لا إدخال ولا تعديل ولا مرفق)</summary>
        public static bool IsStale(SupervisionProjectStatus status, DateTime lastActivityAt, int staleDays, DateTime now) =>
            status == SupervisionProjectStatus.Running && lastActivityAt.AddDays(staleDays) <= now;

        // ════════════════════ العقد ════════════════════

        /// <summary>البيانات والبنود تُعدَّل قيد الإعداد فقط؛ بعد التوقيع يُعاد إلى الإعداد بسبب (وأمر التغيير حين يصل نموذجه)</summary>
        public static bool IsEditable(SupervisionContractStatus status) => status == SupervisionContractStatus.Preparing;

        /// <summary>انتهى أمره: مستلم نهائياً أو مفسوخ أو ملغى (لا يمنع إكمال المشروع أو إلغاءه)</summary>
        public static bool IsClosed(SupervisionContractStatus status) =>
            status is SupervisionContractStatus.FinallyAccepted or SupervisionContractStatus.Terminated or SupervisionContractStatus.Cancelled;

        /// <summary>
        /// سعر الصرف يُكتب ويُعدَّل بعد التوقيع أيضاً: لا يدخل في قيمة العقد ولا غرامته ولا تأميناته، بل في متوسط إنجاز مشروع عقوده
        /// بعملتين. ولا معنى له لعقد بالليرة، ولا لمفسوخ أو ملغى (خارج المتوسط).
        /// </summary>
        public static bool TakesExchangeRate(SupervisionCurrency currency, SupervisionContractStatus status) =>
            currency == SupervisionCurrency.Usd && CountsAsContracted(status);

        /// <summary>الملغى والمفسوخ لا تُحسب كمياتهما متعاقداً عليها</summary>
        public static bool CountsAsContracted(SupervisionContractStatus status) =>
            status is not (SupervisionContractStatus.Terminated or SupervisionContractStatus.Cancelled);

        /// <summary>إعادته إلى الإعداد لتصحيح خطأ: بعد التوقيع وقبل المباشرة</summary>
        public static bool CanReturnToPreparation(SupervisionContractStatus status) =>
            status is SupervisionContractStatus.AwaitingCertification or SupervisionContractStatus.AwaitingCommencement;

        /// <summary>الإلغاء قبل المباشرة</summary>
        public static bool CanCancel(SupervisionContractStatus status) =>
            status is SupervisionContractStatus.Preparing or SupervisionContractStatus.AwaitingCertification
                or SupervisionContractStatus.AwaitingCommencement;

        /// <summary>الفسخ لعقد موقّع لم ينتهِ أمره</summary>
        public static bool CanTerminate(SupervisionContractStatus status) =>
            status != SupervisionContractStatus.Preparing && !IsClosed(status);

        /// <summary>من التوقيع حتى الاستلام النهائي: يُنبَّه إن نقص التأمين النهائي المحجوز عن المطلوب</summary>
        public static bool NeedsFinalGuarantee(SupervisionContractStatus status) =>
            status is SupervisionContractStatus.AwaitingCertification or SupervisionContractStatus.AwaitingCommencement
                or SupervisionContractStatus.Running or SupervisionContractStatus.WorksEnded or SupervisionContractStatus.ProvisionallyAccepted;

        /// <summary>التأمين النهائي يضمن العقد حتى استلامه نهائياً: الإفراج عنه قبل ذلك (تبديل كفالة، خفض متفق عليه) يُكتب سببه</summary>
        public static bool ReleaseNeedsReason(SupervisionGuaranteeKind kind, SupervisionContractStatus contract) =>
            kind == SupervisionGuaranteeKind.Final && NeedsFinalGuarantee(contract);

        /// <summary>تاريخ الإنجاز التعاقدي = المباشرة + المدة (نموذج أمر المباشرة P_02)</summary>
        public static DateTime? PlannedEnd(DateTime? commencement, int durationDays) =>
            commencement?.Date.AddDays(durationDays);

        /// <summary>المنقضي من مدة العقد: 0 يوم المباشرة، 100 يوم الإنجاز التعاقدي، وأكثر منها للمتأخر؛ null قبل المباشرة</summary>
        public static int? ElapsedPercent(DateTime? commencement, int durationDays, DateTime asOf) =>
            commencement is DateTime start && durationDays > 0
                ? (int)Math.Floor(Math.Max(0, (asOf.Date - start.Date).Days) * 100m / durationDays)
                : null;

        /// <summary>درجتا نهاية المدة في TimeAlert: اقتربت (بقي أسبوع أو أقل)، وانتهت والأعمال جارية. وبعدهما بلوغ غرامة التأخير سقفها</summary>
        public const int TimeEnding = 99;
        public const int TimeOver = 100;
        public const int PenaltyCapped = 101;
        private const int TimeEndingDays = 7;

        /// <summary>درجة تنبيه المدة المستحقة اليوم لعقد قيد التنفيذ: 25 ثم 50 ثم 75 ثم درجتا النهاية؛ 0 = لا شيء بعد</summary>
        public static int TimeAlert(DateTime commencement, int durationDays, DateTime today)
        {
            if (today.Date < commencement.Date) return 0;
            var left = (PlannedEnd(commencement, durationDays)!.Value - today.Date).Days;
            if (left < 0) return TimeOver;
            if (left <= TimeEndingDays) return TimeEnding;
            return ElapsedPercent(commencement, durationDays, today) switch
            {
                >= 75 => 75,
                >= 50 => 50,
                >= 25 => 25,
                _ => 0
            };
        }

        /// <summary>قيمة سطر = الكمية × السعر الإفرادي لمنزلتين (نصف المنزلة إلى أعلى كـ ROUND في SQL Server)</summary>
        public static decimal LineTotal(decimal quantity, decimal unitPrice) =>
            Math.Round(quantity * unitPrice, 2, MidpointRounding.AwayFromZero);

        /// <summary>التأمين النهائي المطلوب من قيمة العقد</summary>
        public static decimal RequiredGuarantee(decimal value, decimal percent) =>
            Math.Round(value * percent / 100m, 2, MidpointRounding.AwayFromZero);

        /// <summary>قرار التأمين لا يمنعه إلغاء المشروع (الكفالة تُعاد بعده)، ويمنعه إكماله (لا محجوز فيه، والتراجع يعيده محجوزاً)</summary>
        public static bool CanDecideGuarantees(SupervisionProjectStatus project) => project != SupervisionProjectStatus.Completed;

        /// <summary>المحجوز يُفرج عنه أو يُصادر، والمقرَّر يُتراجع عنه فقط</summary>
        public static IReadOnlyList<SupervisionGuaranteeStatus> NextStatuses(SupervisionGuaranteeStatus status) =>
            status == SupervisionGuaranteeStatus.Held
                ? [SupervisionGuaranteeStatus.Released, SupervisionGuaranteeStatus.Forfeited]
                : [SupervisionGuaranteeStatus.Held];

        /// <summary>
        /// تنبيه الانتهاء المستحق: الأول ضمن مدته، والثاني ضمن مدته الأقصر أو بعد الانتهاء (ويغني عن أول فات موعده). مرة لكل منهما.
        /// </summary>
        public static SupervisionGuaranteeAlert DueAlert(DateTime expiry, DateTime today, int firstDays, int secondDays, DateTime? firstSent, DateTime? secondSent)
        {
            var days = (expiry.Date - today.Date).Days;
            if (secondSent != null) return SupervisionGuaranteeAlert.None;
            if (days <= secondDays) return SupervisionGuaranteeAlert.Second;
            return days <= firstDays && firstSent == null ? SupervisionGuaranteeAlert.First : SupervisionGuaranteeAlert.None;
        }

        /// <summary>«يوم واحد»، «يومين»، «5 أيام»، «30 يوماً»</summary>
        public static string DaysText(int days) => days switch
        {
            1 => "يوم واحد",
            2 => "يومين",
            >= 3 and <= 10 => $"{days} أيام",
            _ => $"{days} يوماً"
        };

        /// <summary>«تأمين نهائي (كفالة مصرفية رقم 12) — اسم المقاول» للإشعارات وعناوين السجل</summary>
        public static string GuaranteeLabel(SupervisionGuaranteeKind kind, SupervisionGuaranteeForm form, string? number, string contractorName) =>
            $"{Name(kind)} ({Name(form)}{(Clean(number) is string n ? $" رقم {n}" : string.Empty)}) — {contractorName}";

        // ════════════════════ المقاول ════════════════════

        /// <summary>يُتعاقد معه: نشط، أو انتهت مدة إيقافه أو حرمانه</summary>
        public static bool IsEligible(SupervisionContractorStatus status, DateTime? until, DateTime today) =>
            status == SupervisionContractorStatus.Active || (until is DateTime end && end.Date < today.Date);

        public static void EnsureEligible(SupervisionContractor contractor, DateTime today)
        {
            if (IsEligible(contractor.Status, contractor.StatusUntil, today)) return;
            var until = contractor.StatusUntil is DateTime end ? $" حتى {end:yyyy/MM/dd}" : string.Empty;
            throw new InvalidOperationException(
                $"«{contractor.Name}» {Name(contractor.Status)}{until}: {contractor.StatusReason} — لا يُتعاقد معه");
        }

        /// <summary>تنبيهات لا تمنع: وثائق المقاول المنتهية</summary>
        public static List<string> ContractorWarnings(DateTime? registerExpiry, DateTime? unionExpiry, DateTime today)
        {
            var warnings = new List<string>();
            if (registerExpiry is DateTime r && r.Date < today.Date) warnings.Add($"انتهى سجله التجاري في {r:yyyy/MM/dd}");
            if (unionExpiry is DateTime u && u.Date < today.Date) warnings.Add($"انتهت عضويته في نقابة المقاولين في {u:yyyy/MM/dd}");
            return warnings;
        }

        // ════════════════════ الشروط المالية ════════════════════

        /// <summary>ينسخ الشروط بين الإعدادات والعقد ونماذج الإدخال والعرض</summary>
        public static void CopyTerms(ISupervisionTerms from, ISupervisionTerms to)
        {
            to.DailyPenaltyPercent = from.DailyPenaltyPercent;
            to.PenaltyDoublesEveryDays = from.PenaltyDoublesEveryDays;
            to.PenaltyCapPercent = from.PenaltyCapPercent;
            to.MaxDelayDays = from.MaxDelayDays;
            to.FinalGuaranteePercent = from.FinalGuaranteePercent;
            to.RetentionPercent = from.RetentionPercent;
            to.ChangeLimitPercent = from.ChangeLimitPercent;
            to.WarrantyMonths = from.WarrantyMonths;
        }

        /// <summary>
        /// إعدادات فرع لم يحفظ إعداداته بعد. ملفات الفرع متعارضة في هذه القيم (docs/SUPERVISION_BRANCH_ANALYSIS.md، القسم 10)،
        /// فأُخذ الأكثر ذكراً فيها، والمخوَّل يعدّلها من صفحة الإعدادات.
        /// </summary>
        public static SupervisionSettings DefaultSettings(int branchId) => new()
        {
            BranchId = branchId,
            DailyPenaltyPercent = 1m,
            PenaltyCapPercent = 20m,
            FinalGuaranteePercent = 10m,
            RetentionPercent = 15m,
            ChangeLimitPercent = 25m,
            WarrantyMonths = 12,
            StaleProjectDays = 30,
            VisitEntryDays = 3,
            ContractorStartDays = 7,
            GuaranteeFirstAlertDays = 30,
            GuaranteeSecondAlertDays = 15,
            MinAnnouncementDays = 15,
            OfferValidityDays = 30,
            DocsPassScore = 60m,
            TechnicalPassScore = 70m,
            TechnicalWeightPercent = 60m,
            ObjectionDays = 0,
            CommitteeValidityMonths = 3,
            StepTargetDays = 7
        };
    }
}
