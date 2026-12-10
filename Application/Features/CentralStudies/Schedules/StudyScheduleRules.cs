using Application.Common;
using Domain.Entities.CentralStudiesBranch;

namespace Application.Features.CentralStudies.Schedules
{
    /// <summary>
    /// خطوة مخطط التنفيذ الزمني الإلزامية (قرار المستخدم 2026-12-03): بعد اعتماد ضبط الجودة يرفع التخطيط وإدارة المشاريع
    /// (UploadStudyExecutionSchedule، مشاريع فرعه، في المسارين) ملف PDF، وملف XML اختيارياً (من Primavera P6 أو MS Project)
    /// للعرض التفاعلي، ثم يؤكد الخطوة. الـ PDF وحده إلزامي (قرار المستخدم في اليوم نفسه).
    /// بعد التأكيد (الخطوة 4) تراه إدارة التصميم (SignStudyAsDesignManagement، مشاريع فرعه) فتوافق عليه أو تعيده إلى التخطيط بسبب
    /// (قرار المستخدم 2026-12-10)، وبعد موافقتها الطباعة والأرشفة ثم تسليم المشروع.
    /// المصدر الوحيد لمن يرى المخطط ومن يرفعه ومن يوافق عليه ومتى.
    /// </summary>
    public static class StudyScheduleRules
    {
        /// <summary>ملف XML يُقرأ للعرض التفاعلي عند كل فتح؛ أكبر منه يُرفض (ملفات P6 وMS Project عادةً بضعة ميغابايتات)</summary>
        public const long MaxXmlBytes = 50L * 1024 * 1024;

        /// <summary>
        /// يرى المخطط من يرى المشروع كاملاً (ViewFullStudyProject أو مدير المشروع أو مدير النظام) ومن يملك رفعه، وإدارة التصميم
        /// التي توافق عليه، في فرع المشروع
        /// </summary>
        public static bool CanView(Viewer viewer, int branchId, bool viewsFullProject) =>
            StudyRules.InScope(viewer, branchId) && viewer.Has(StudyPermissions.ViewProjects)
            && (viewsFullProject || viewer.Has(StudyPermissions.UploadSchedule) || viewer.Has(StudyPermissions.SignAsDesignManagement));

        /// <summary>
        /// الرفع والاستبدال: المشروع جارٍ، بعد اعتماد ضبط الجودة (3)، أو بعد تأكيد المخطط (4) ما لم توافق عليه إدارة التصميم، ولا تسليم معلّق.
        /// في الخطوة 4 ملف XML وحده (الـ PDF بين يدي إدارة التصميم — يُستبدل بعد إعادته)، وبعد موافقتها لا شيء: ما وافقت عليه هو ما يُطبع.
        /// بعد الأرشفة (5) يُقفل (رفض التسليم يعيد المشروع إلى الأقسام فيُرفع من جديد).
        /// </summary>
        public static bool CanUpload(Viewer viewer, int branchId, StudyProjectStatus status, StudyQualityPhase phase, bool handoverPending,
            bool scheduleApproved = false) =>
            StudyRules.InScope(viewer, branchId) && viewer.Has(StudyPermissions.UploadSchedule)
            && status == StudyProjectStatus.Running
            && (phase == StudyQualityPhase.QualityApproved || (phase == StudyQualityPhase.ScheduleUploaded && !scheduleApproved))
            && !handoverPending;

        /// <summary>موافقة إدارة التصميم أو إعادتها: في فرع المشروع، والمشروع جارٍ في الخطوة 4 قبل موافقتها ولا تسليم معلّق</summary>
        public static bool CanDecide(Viewer viewer, int branchId, StudyProjectStatus status, StudyQualityPhase phase, bool scheduleApproved,
            bool handoverPending) =>
            StudyRules.InScope(viewer, branchId) && viewer.Has(StudyPermissions.SignAsDesignManagement)
            && status == StudyProjectStatus.Running && phase == StudyQualityPhase.ScheduleUploaded && !scheduleApproved && !handoverPending;

        /// <summary>التأكيد: الخطوة 3 وفي المشروع ملف PDF (ملف XML اختياري)</summary>
        public static bool CanSubmit(Viewer viewer, int branchId, StudyProjectStatus status, StudyQualityPhase phase, bool hasPdf) =>
            CanUpload(viewer, branchId, status, phase, false) && phase == StudyQualityPhase.QualityApproved && hasPdf;

        /// <summary>400 بسبب واضح حين لا تسمح حالة المشروع بالرفع (الصلاحية والفرع يُفحصان قبلها)</summary>
        public static void EnsureUploadAllowed(StudyProject project, bool handoverPending, StudyScheduleFileKind kind)
        {
            if (project.Status != StudyProjectStatus.Running)
                throw new InvalidOperationException("يُرفع مخطط التنفيذ الزمني لمشروع جارٍ فقط");
            if (project.QualityPhase < StudyQualityPhase.QualityApproved)
                throw new InvalidOperationException("يُرفع مخطط التنفيذ الزمني بعد اعتماد ضبط الجودة المشروع");
            if (project.QualityPhase >= StudyQualityPhase.Archived || handoverPending)
                throw new InvalidOperationException("طُبعت مخططات المشروع وأُرشفت وتسليمه قيد التوقيع — لا يُستبدل مخطط التنفيذ الزمني");
            if (project.QualityPhase == StudyQualityPhase.ScheduleUploaded && project.ScheduleApprovedAt != null)
                throw new InvalidOperationException("وافقت إدارة التصميم على مخطط التنفيذ الزمني — لا يُستبدل (ما وافقت عليه هو ما يُطبع)");
            if (project.QualityPhase == StudyQualityPhase.ScheduleUploaded && kind == StudyScheduleFileKind.Pdf)
                throw new InvalidOperationException("ملف PDF للمخطط بانتظار موافقة إدارة التصميم — يُستبدل بعد أن تعيده إلى التخطيط");
        }

        /// <summary>400 بسبب واضح حين لا تسمح حالة المشروع بقرار إدارة التصميم (الصلاحية والفرع يُفحصان قبلها)</summary>
        public static void EnsureDecisionAllowed(StudyProject project, bool handoverPending)
        {
            if (project.Status != StudyProjectStatus.Running)
                throw new InvalidOperationException("يُقرَّر مخطط التنفيذ الزمني لمشروع جارٍ فقط");
            if (project.QualityPhase < StudyQualityPhase.ScheduleUploaded)
                throw new InvalidOperationException("لم يُؤكَّد رفع مخطط التنفيذ الزمني بعد — يرفعه التخطيط وإدارة المشاريع ويؤكده");
            if (project.QualityPhase > StudyQualityPhase.ScheduleUploaded || handoverPending)
                throw new InvalidOperationException("طُبعت مخططات المشروع وأُرشفت — تسليم المشروع قيد التوقيع");
            if (project.ScheduleApprovedAt != null)
                throw new InvalidOperationException("وافقت إدارة التصميم على مخطط التنفيذ الزمني مسبقاً — الخطوة التالية الطباعة والأرشفة");
        }

        /// <summary>تسليم معلّق: سطر لم يُقرَّر بعد ولم يُرفض التسليم (القاعدة نفسها في الإحالة والأرشفة)</summary>
        public static bool IsHandoverPending(IEnumerable<StudyDecision> decisions)
        {
            var list = decisions.ToList();
            return list.Any(d => d == StudyDecision.Pending) && list.All(d => d != StudyDecision.Rejected);
        }
    }
}
