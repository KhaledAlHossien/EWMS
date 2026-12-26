using Application.Common;
using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;

namespace Application.Features.CentralStudies
{
    /// <summary>
    /// تعديل تاريخ النهاية المخطط لمشروع أو مرحلة أو مهمة بسبب (تمديد المدة — قرار المستخدم 2026-12-20). مصدر واحد للأعلام
    /// وللأوامر (StudyProjects|StudyStages|StudyTasks/EndDate/{id}). كل تعديل سطر في StudyEndDateChanges يُعرض في المشروع.
    /// - المشروع: جارٍ أو معلّق، لمن يعدّل المشروع (EditStudyProject) ويدير خطته بحسب مساره، في أي خطوة.
    /// - المرحلة: مرحلة عمل أو جودة غير مغلقة، لمن يدير مراحل الخطوة الحالية (EditStudyStage، كتعديل المرحلة).
    /// - المهمة: غير منجزة في مرحلة مفتوحة، لمن يعدّل مهام المرحلة (EditStudyTask والقسم المسؤول).
    /// </summary>
    public static class StudyEndDateRules
    {
        public const int MaxReason = 500;

        public static bool CanChangeProject(Viewer viewer, int branchId, StudyProjectStatus status, StudyRules.PlanAccess access) =>
            status is StudyProjectStatus.Running or StudyProjectStatus.Suspended && StudyRules.InScope(viewer, branchId)
            && viewer.Has(StudyPermissions.EditProject) && access.Work;

        public static bool CanChangeStage(Viewer viewer, StudyProject project, ProjectStage stage, StudyRules.PlanAccess access) =>
            project.Status is StudyProjectStatus.Running or StudyProjectStatus.Suspended && StudyRules.InScope(viewer, project.BranchId)
            && viewer.Has("EditStudyStage") && stage.LinkedDocument == StudyLinkedDocument.None && stage.Status != StudyStageStatus.Closed
            && StudyRules.CanManageStage(access, StudyRules.StagePhase(project), stage.IsQualityControl);

        /// <summary>التاريخ الجديد لا يسبق البداية المخططة ويختلف عن الحالي (400 بالسبب)</summary>
        public static void EnsureValid(DateTime? current, DateTime next, DateTime? plannedStart)
        {
            if (plannedStart is DateTime start && next.Date < start.Date)
                throw new InvalidOperationException($"تاريخ النهاية لا يسبق البداية المخططة ({start:yyyy/MM/dd})");
            if (current?.Date == next.Date)
                throw new InvalidOperationException("تاريخ النهاية الجديد هو نفسه الحالي");
        }

        public static StudyEndDateChange Change(Viewer viewer, int projectId, StudyEntityType type, int id, string title,
            DateTime? oldEnd, DateTime newEnd, string reason) => new()
        {
            ProjectId = projectId,
            EntityType = type,
            EntityId = id,
            Title = title.Length > 300 ? title[..300] : title,
            OldEndDate = oldEnd?.Date,
            NewEndDate = newEnd.Date,
            Reason = reason.Trim(),
            ChangedByUserId = viewer.Id,
            ChangedAt = DateTime.Now
        };

        public static string Describe(DateTime? oldEnd, DateTime newEnd, string reason) =>
            $"{(oldEnd == null ? "بلا تاريخ" : oldEnd.Value.ToString("yyyy/MM/dd"))} ← {newEnd:yyyy/MM/dd} — السبب: {reason.Trim()}";
    }
}
