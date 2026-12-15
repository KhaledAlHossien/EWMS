using Application.Common;
using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;

namespace Application.Features.CentralStudies.Archives
{
    /// <summary>
    /// خطوة «الطباعة والأرشفة» الإلزامية (قرار المستخدم 2026-12-05): بعد تأكيد الجدول الزمني لتنفيذ المشروع واكتمال تواقيعه (2026-12-10) يعرض مكتب الطباعة والأرشفة
    /// (قسم إدارة المشاريع) مخططات المشروع بملفاتها فيطبعها، ثم يؤكد الخطوة بزر. بعدها «تسليم المشروع» بتأكيد واحد (قرار المستخدم 2026-12-10،
    /// بدل تواقيع إدارة المشاريع ورئيس الفرع — وقّعوا الجدول الزمني لتنفيذ المشروع قبلُ): من يملك ConfirmStudyProjectHandover (الديوان أو التنسيق
    /// والارتباط) في فرع المشروع، أياً كان مساره، فيكتمل المشروع. لا رفض في التسليم.
    /// المصدر الوحيد لمن يرى الصفحة ومن يؤكد الأرشفة والتسليم ومتى تُقفل المخططات.
    /// </summary>
    public static class StudyArchiveRules
    {
        public const string DrawingsArchived =
            "طُبعت مخططات المشروع وأُرشفت — لا تُعدَّل المخططات ولا ملفاتها";

        /// <summary>يرى الصفحة من يرى مخططات المشروع ومكتب الطباعة والأرشفة، في فرع المشروع</summary>
        public static bool CanView(Viewer viewer, int branchId) =>
            StudyRules.InScope(viewer, branchId)
            && (viewer.Has(StudyPermissions.ViewDrawings) || viewer.Has(StudyPermissions.ArchiveDrawings));

        /// <summary>التأكيد: مكتب الطباعة والأرشفة، والمشروع جارٍ بعد تأكيد الجدول الزمني لتنفيذ المشروع واكتمال تواقيعه (الخطوة 4)</summary>
        public static bool CanConfirm(Viewer viewer, int branchId, StudyProjectStatus status, StudyQualityPhase phase, bool scheduleApproved) =>
            StudyRules.InScope(viewer, branchId) && viewer.Has(StudyPermissions.ArchiveDrawings)
            && status == StudyProjectStatus.Running && phase == StudyQualityPhase.ScheduleUploaded && scheduleApproved;

        /// <summary>بعد الأرشفة تُقفل المخططات ونسخها وملفاتها: ما طُبع هو ما يُسلَّم</summary>
        public static bool DrawingsLocked(StudyProject project) => project.QualityPhase >= StudyQualityPhase.Archived;

        /// <summary>نسخة المعماري التي تُطبع: آخر نسخة معتمدة، وإلا آخر نسخة (تُعرض حالتها)</summary>
        public static ArchitecturalVersion? PrintedVersion(IEnumerable<ArchitecturalVersion> versions)
        {
            var list = versions.OrderByDescending(v => v.VersionNumber).ToList();
            return list.FirstOrDefault(v => v.Status == DrawingStatus.Approved) ?? list.FirstOrDefault();
        }

        /// <summary>400 بسبب واضح حين لا تسمح حالة المشروع بالتأكيد (الصلاحية والفرع يُفحصان قبلها)</summary>
        public static void EnsureConfirmAllowed(StudyProject project)
        {
            if (project.Status != StudyProjectStatus.Running)
                throw new InvalidOperationException("تُؤكَّد الطباعة والأرشفة لمشروع جارٍ فقط");
            if (project.QualityPhase >= StudyQualityPhase.Archived)
                throw new InvalidOperationException("أُكّدت الطباعة والأرشفة مسبقاً — المشروع بانتظار تأكيد تسليمه");
            if (project.QualityPhase < StudyQualityPhase.QualityApproved)
                throw new InvalidOperationException("ضبط الجودة خطوة إلزامية — تُطبع المخططات بعد اعتماده ورفع الجدول الزمني لتنفيذ المشروع");
            if (project.QualityPhase != StudyQualityPhase.ScheduleUploaded)
                throw new InvalidOperationException("الجدول الزمني لتنفيذ المشروع خطوة إلزامية — يرفعه التخطيط وإدارة المشاريع ويؤكده، ثم تُطبع المخططات");
            if (project.ScheduleApprovedAt == null)
                throw new InvalidOperationException("الجدول الزمني لتنفيذ المشروع قيد التوقيع — تُطبع المخططات بعد اكتمال تواقيعه");
            if (!StudyRules.ReadyForCompletion(project.Stages.Select(s => (s.LinkedDocument, s.Status)).ToList()))
                throw new InvalidOperationException(project.Stages.Any(s => s.LinkedDocument == StudyLinkedDocument.None)
                    ? "أغلق كل مراحل المشروع قبل الطباعة والأرشفة"
                    : "لا مراحل عمل في المشروع — أضف مراحله وأغلقها قبل الطباعة والأرشفة");
        }

        /// <summary>تأكيد التسليم: ConfirmStudyProjectHandover في فرع المشروع (أي مسار)، والمشروع جارٍ بعد الطباعة والأرشفة (الخطوة 5)</summary>
        public static bool CanConfirmHandover(Viewer viewer, int branchId, StudyProjectStatus status, StudyQualityPhase phase) =>
            StudyRules.InScope(viewer, branchId) && viewer.Has(StudyPermissions.ConfirmHandover)
            && status == StudyProjectStatus.Running && phase == StudyQualityPhase.Archived;

        /// <summary>400 بسبب واضح حين لا تسمح حالة المشروع بتأكيد التسليم (الصلاحية والفرع يُفحصان قبلها)</summary>
        public static void EnsureHandoverAllowed(StudyProject project)
        {
            if (project.Status == StudyProjectStatus.Completed)
                throw new InvalidOperationException("سُلّم المشروع مسبقاً");
            if (project.Status != StudyProjectStatus.Running)
                throw new InvalidOperationException("يُؤكَّد تسليم مشروع جارٍ فقط");
            if (project.QualityPhase != StudyQualityPhase.Archived)
                throw new InvalidOperationException("يُؤكَّد التسليم بعد الطباعة والأرشفة — يؤكدها مكتب الطباعة والأرشفة أولاً");
        }
    }
}
