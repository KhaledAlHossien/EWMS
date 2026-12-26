using Application.Common;
using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;

namespace Application.Features.CentralStudies.Schedules
{
    /// <summary>
    /// خطوة الجدول الزمني لتنفيذ المشروع الإلزامية (قرار المستخدم 2026-12-03): بعد اعتماد ضبط الجودة يرفع التخطيط وإدارة المشاريع
    /// (UploadStudyExecutionSchedule، مشاريع فرعه، في المسارين) ملف PDF وملف XML (من Primavera P6 أو MS Project)، كلاهما إلزامي منذ 2026-12-20
    /// للعرض التفاعلي، ثم يؤكد الخطوة. الـ PDF وحده إلزامي (قرار المستخدم في اليوم نفسه).
    /// بعد التأكيد (الخطوة 4) يُعتمد بتواقيع مرتبة بحسب المسار (قرار المستخدم 2026-12-10، StudyRules.RequiredSigners):
    /// المركزية = إدارة التصميم ثم إدارة المشاريع ثم رئيس الفرع، والفرع الجغرافي = ضبط الجودة ثم التنسيق والارتباط ثم إدارة المشاريع
    /// ثم رئيس الفرع. أي رفض يعيده إلى التخطيط بسببه، واكتمالها = الموافقة، وبعدها الطباعة والأرشفة ثم تسليم المشروع.
    /// المصدر الوحيد لمن يرى المخطط ومن يرفعه ومن يوافق عليه ومتى.
    /// </summary>
    public static class StudyScheduleRules
    {
        /// <summary>ملف XML يُقرأ للعرض التفاعلي عند كل فتح؛ أكبر منه يُرفض (ملفات P6 وMS Project عادةً بضعة ميغابايتات)</summary>
        public const long MaxXmlBytes = 50L * 1024 * 1024;

        /// <summary>
        /// يرى المخطط من يرى المشروع كاملاً (ViewFullStudyProject أو مدير المشروع أو مدير النظام) ومن يملك رفعه، ومن يوقّع اعتماده
        /// في أحد المسارين (Signers)، في فرع المشروع
        /// </summary>
        public static bool CanView(Viewer viewer, int branchId, bool viewsFullProject) =>
            StudyRules.InScope(viewer, branchId) && viewer.Has(StudyPermissions.ViewProjects)
            && (viewsFullProject || viewer.Has(StudyPermissions.UploadSchedule) || Signers.Any(r => viewer.Has(StudyRules.SignPermission(r))));

        /// <summary>كل صفات موقّعي المخطط في المسارين</summary>
        public static readonly IReadOnlyList<StudySignerRole> Signers =
            StudyRules.RequiredSigners(StudyEntityType.ExecutionSchedule, StudyTrack.Full)
                .Union(StudyRules.RequiredSigners(StudyEntityType.ExecutionSchedule, StudyTrack.Coordination)).ToList();

        /// <summary>
        /// الرفع والاستبدال: المشروع جارٍ، بعد اعتماد ضبط الجودة (3)، أو بعد تأكيد المخطط (4) ما لم تكتمل تواقيعه، ولا تسليم معلّق.
        /// في الخطوة 4 ملف XML وحده (الـ PDF قيد التوقيع — يُستبدل بعد إعادته)، وبعد اعتماده لا شيء: ما اعتُمد هو ما يُطبع.
        /// بعد الأرشفة (5) يُقفل (رفض التسليم يعيد المشروع إلى الأقسام فيُرفع من جديد).
        /// </summary>
        public static bool CanUpload(Viewer viewer, int branchId, StudyProjectStatus status, StudyQualityPhase phase, bool handoverPending,
            bool scheduleApproved = false) =>
            StudyRules.InScope(viewer, branchId) && viewer.Has(StudyPermissions.UploadSchedule)
            && status == StudyProjectStatus.Running
            && (phase == StudyQualityPhase.QualityApproved || (phase == StudyQualityPhase.ScheduleUploaded && !scheduleApproved))
            && !handoverPending;

        /// <summary>التأكيد: الخطوة 3 وفي المشروع ملفا PDF وXML</summary>
        public static bool CanSubmit(Viewer viewer, int branchId, StudyProjectStatus status, StudyQualityPhase phase, bool hasFiles) =>
            CanUpload(viewer, branchId, status, phase, false) && phase == StudyQualityPhase.QualityApproved && hasFiles;

        /// <summary>ملفا الجدول الزمني (PDF وXML) كلاهما إلزامي قبل التأكيد (2026-12-20)</summary>
        public static bool HasBothFiles(IEnumerable<int> kinds)
        {
            var set = kinds.ToHashSet();
            return set.Contains((int)StudyScheduleFileKind.Pdf) && set.Contains((int)StudyScheduleFileKind.Xml);
        }

        public const string BothFilesRequired = "ارفع ملفي الجدول الزمني لتنفيذ المشروع (PDF وXML) قبل التأكيد";

        /// <summary>400 بسبب واضح حين لا تسمح حالة المشروع بالرفع (الصلاحية والفرع يُفحصان قبلها)</summary>
        public static void EnsureUploadAllowed(StudyProject project, bool handoverPending, StudyScheduleFileKind kind)
        {
            if (project.Status != StudyProjectStatus.Running)
                throw new InvalidOperationException("يُرفع الجدول الزمني لتنفيذ مشروع جارٍ فقط");
            if (project.QualityPhase < StudyQualityPhase.QualityApproved)
                throw new InvalidOperationException("يُرفع الجدول الزمني لتنفيذ المشروع بعد اعتماد ضبط الجودة المشروع");
            if (project.QualityPhase >= StudyQualityPhase.Archived || handoverPending)
                throw new InvalidOperationException("طُبعت مخططات المشروع وأُرشفت وتسليمه قيد التوقيع — لا يُستبدل الجدول الزمني لتنفيذ المشروع");
            if (project.QualityPhase == StudyQualityPhase.ScheduleUploaded && project.ScheduleApprovedAt != null)
                throw new InvalidOperationException("اعتُمد الجدول الزمني لتنفيذ المشروع بكامل تواقيعه — لا يُستبدل (ما اعتُمد هو ما يُطبع)");
            if (project.QualityPhase == StudyQualityPhase.ScheduleUploaded && kind == StudyScheduleFileKind.Pdf)
                throw new InvalidOperationException("ملف PDF للجدول قيد التوقيع — يُستبدل بعد أن يُعاد إلى التخطيط");
        }

        /// <summary>400 بسبب واضح حين لا تسمح حالة المشروع بقرار على تواقيع المخطط (الصلاحية والفرع والترتيب تُفحص بعدها)</summary>
        public static void EnsureDecisionAllowed(StudyProject project, bool handoverPending)
        {
            if (project.Status != StudyProjectStatus.Running)
                throw new InvalidOperationException("يُقرَّر الجدول الزمني لتنفيذ مشروع جارٍ فقط");
            if (project.QualityPhase < StudyQualityPhase.ScheduleUploaded)
                throw new InvalidOperationException("لم يُؤكَّد رفع الجدول الزمني لتنفيذ المشروع بعد — يرفعه التخطيط وإدارة المشاريع ويؤكده");
            if (project.QualityPhase > StudyQualityPhase.ScheduleUploaded || handoverPending)
                throw new InvalidOperationException("طُبعت مخططات المشروع وأُرشفت — تسليم المشروع قيد التوقيع");
            if (project.ScheduleApprovedAt != null)
                throw new InvalidOperationException("اعتُمد الجدول الزمني لتنفيذ المشروع بكامل تواقيعه مسبقاً — الخطوة التالية الطباعة والأرشفة");
        }

        /// <summary>تسليم معلّق: سطر لم يُقرَّر بعد ولم يُرفض التسليم (القاعدة نفسها في الإحالة والأرشفة)</summary>
        public static bool IsHandoverPending(IEnumerable<StudyDecision> decisions)
        {
            var list = decisions.ToList();
            return list.Any(d => d == StudyDecision.Pending) && list.All(d => d != StudyDecision.Rejected);
        }
    }
}
