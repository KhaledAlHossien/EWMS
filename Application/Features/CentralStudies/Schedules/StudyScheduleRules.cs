using Application.Common;
using Domain.Entities.CentralStudiesBranch;

namespace Application.Features.CentralStudies.Schedules
{
    /// <summary>
    /// خطوة مخطط التنفيذ الزمني الإلزامية (قرار المستخدم 2026-12-03): بعد اعتماد ضبط الجودة يرفع التخطيط وإدارة المشاريع
    /// (UploadStudyExecutionSchedule، مشاريع فرعه، في المسارين) ملف PDF، وملف XML اختيارياً (من Primavera P6 أو MS Project)
    /// للعرض التفاعلي، ثم يؤكد الخطوة فينتقل المشروع إلى الطباعة والأرشفة ثم تسليم المشروع. الـ PDF وحده إلزامي (قرار المستخدم في اليوم نفسه).
    /// المصدر الوحيد لمن يرى المخطط ومن يرفعه ومتى.
    /// </summary>
    public static class StudyScheduleRules
    {
        /// <summary>ملف XML يُقرأ للعرض التفاعلي عند كل فتح؛ أكبر منه يُرفض (ملفات P6 وMS Project عادةً بضعة ميغابايتات)</summary>
        public const long MaxXmlBytes = 50L * 1024 * 1024;

        /// <summary>
        /// يرى المخطط من يرى المشروع كاملاً (ViewFullStudyProject أو مدير المشروع أو مدير النظام) ومن يملك رفعه، في فرع المشروع
        /// </summary>
        public static bool CanView(Viewer viewer, int branchId, bool viewsFullProject) =>
            StudyRules.InScope(viewer, branchId) && viewer.Has(StudyPermissions.ViewProjects)
            && (viewsFullProject || viewer.Has(StudyPermissions.UploadSchedule));

        /// <summary>
        /// الرفع والاستبدال: المشروع جارٍ، بعد اعتماد ضبط الجودة (3) أو بعد تأكيد المخطط وقبل الطباعة والأرشفة (4)، ولا تسليم معلّق.
        /// بعد الأرشفة (5) يُقفل: طُبع ما رُفع (رفض التسليم يعيد المشروع إلى الأقسام فيُرفع من جديد).
        /// </summary>
        public static bool CanUpload(Viewer viewer, int branchId, StudyProjectStatus status, StudyQualityPhase phase, bool handoverPending) =>
            StudyRules.InScope(viewer, branchId) && viewer.Has(StudyPermissions.UploadSchedule)
            && status == StudyProjectStatus.Running && phase is StudyQualityPhase.QualityApproved or StudyQualityPhase.ScheduleUploaded
            && !handoverPending;

        /// <summary>التأكيد: الخطوة 3 وفي المشروع ملف PDF (ملف XML اختياري)</summary>
        public static bool CanSubmit(Viewer viewer, int branchId, StudyProjectStatus status, StudyQualityPhase phase, bool hasPdf) =>
            CanUpload(viewer, branchId, status, phase, false) && phase == StudyQualityPhase.QualityApproved && hasPdf;

        /// <summary>400 بسبب واضح حين لا تسمح حالة المشروع بالرفع (الصلاحية والفرع يُفحصان قبلها)</summary>
        public static void EnsureUploadAllowed(StudyProject project, bool handoverPending)
        {
            if (project.Status != StudyProjectStatus.Running)
                throw new InvalidOperationException("يُرفع مخطط التنفيذ الزمني لمشروع جارٍ فقط");
            if (project.QualityPhase < StudyQualityPhase.QualityApproved)
                throw new InvalidOperationException("يُرفع مخطط التنفيذ الزمني بعد اعتماد ضبط الجودة المشروع");
            if (project.QualityPhase >= StudyQualityPhase.Archived || handoverPending)
                throw new InvalidOperationException("طُبعت مخططات المشروع وأُرشفت وتسليمه قيد التوقيع — لا يُستبدل مخطط التنفيذ الزمني");
        }

        /// <summary>تسليم معلّق: سطر لم يُقرَّر بعد ولم يُرفض التسليم (القاعدة نفسها في الإحالة والأرشفة)</summary>
        public static bool IsHandoverPending(IEnumerable<StudyDecision> decisions)
        {
            var list = decisions.ToList();
            return list.Any(d => d == StudyDecision.Pending) && list.All(d => d != StudyDecision.Rejected);
        }
    }
}
