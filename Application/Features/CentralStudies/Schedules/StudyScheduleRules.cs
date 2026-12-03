using Application.Common;
using Domain.Entities.CentralStudiesBranch;

namespace Application.Features.CentralStudies.Schedules
{
    /// <summary>
    /// خطوة مخطط التنفيذ الزمني الإلزامية (قرار المستخدم 2026-12-03): بعد اعتماد ضبط الجودة يرفع التخطيط وإدارة المشاريع
    /// (UploadStudyExecutionSchedule، مشاريع فرعه، في المسارين) ملف PDF، وملف XML اختيارياً (من Primavera P6 أو MS Project)
    /// للعرض التفاعلي، ثم يؤكد الخطوة فيُطلب الإنجاز. الـ PDF وحده إلزامي (قرار المستخدم في اليوم نفسه).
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

        /// <summary>الرفع والاستبدال: المشروع جارٍ، بعد اعتماد ضبط الجودة (3) أو بعد تأكيد المخطط (4)، ولا طلب إنجاز معلّق</summary>
        public static bool CanUpload(Viewer viewer, int branchId, StudyProjectStatus status, StudyQualityPhase phase, bool completionPending) =>
            StudyRules.InScope(viewer, branchId) && viewer.Has(StudyPermissions.UploadSchedule)
            && status == StudyProjectStatus.Running && phase >= StudyQualityPhase.QualityApproved && !completionPending;

        /// <summary>التأكيد: الخطوة 3 وفي المشروع ملف PDF (ملف XML اختياري)</summary>
        public static bool CanSubmit(Viewer viewer, int branchId, StudyProjectStatus status, StudyQualityPhase phase, bool hasPdf) =>
            CanUpload(viewer, branchId, status, phase, false) && phase == StudyQualityPhase.QualityApproved && hasPdf;

        /// <summary>400 بسبب واضح حين لا تسمح حالة المشروع بالرفع (الصلاحية والفرع يُفحصان قبلها)</summary>
        public static void EnsureUploadAllowed(StudyProject project, bool completionPending)
        {
            if (project.Status != StudyProjectStatus.Running)
                throw new InvalidOperationException("يُرفع مخطط التنفيذ الزمني لمشروع جارٍ فقط");
            if (project.QualityPhase < StudyQualityPhase.QualityApproved)
                throw new InvalidOperationException("يُرفع مخطط التنفيذ الزمني بعد اعتماد ضبط الجودة المشروع");
            if (completionPending)
                throw new InvalidOperationException("طلب اعتماد الإنجاز قيد التوقيع — لا يُستبدل مخطط التنفيذ الزمني");
        }

        /// <summary>طلب إنجاز معلّق: سطر لم يُقرَّر بعد ولم يُرفض الطلب (القاعدة نفسها في الإحالة وطلب الإنجاز)</summary>
        public static bool IsCompletionPending(IEnumerable<StudyDecision> decisions)
        {
            var list = decisions.ToList();
            return list.Any(d => d == StudyDecision.Pending) && list.All(d => d != StudyDecision.Rejected);
        }
    }
}
