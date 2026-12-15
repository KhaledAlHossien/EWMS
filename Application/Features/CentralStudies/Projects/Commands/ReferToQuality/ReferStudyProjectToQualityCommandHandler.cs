using Application.DTOs.Response.CentralStudies;
using Application.Interfaces.CentralStudies;
using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Projects.Commands.ReferToQuality
{
    /// <summary>
    /// يحيله من يدير مراحل العمل (EditStudyProject + قاعدة المسار: إدارة المشاريع في المركزية، والتنسيق والارتباط في الجغرافي)
    /// بعد إغلاق كل مراحل العمل. يصبح قسم ضبط الجودة مشاركاً في المشروع (لإسناد مهامه)، وتُقفل مراحل العمل حتى يعتمده أو يعيده.
    /// وتُنشأ المرحلة الإلزامية «تقرير ضبط الجودة» بمهمة رفعه (أو يُعاد فتحها في الإحالة التالية) — StudyQualityReportRules.PrepareRound.
    /// </summary>
    public class ReferStudyProjectToQualityCommandHandler : IRequestHandler<ReferStudyProjectToQualityCommand, StudyProjectDto>
    {
        private readonly IStudyProjectService _service;
        private readonly IStudyApprovalService _approvals;
        private readonly StudyKit _kit;
        private readonly StudyProjectSupport _support;

        public ReferStudyProjectToQualityCommandHandler(IStudyProjectService service, IStudyApprovalService approvals, StudyKit kit, StudyProjectSupport support)
        {
            _service = service;
            _approvals = approvals;
            _kit = kit;
            _support = support;
        }

        public async Task<StudyProjectDto> Handle(ReferStudyProjectToQualityCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var project = await _support.LoadAsync(request.Id, viewer);
            if (project.Status != StudyProjectStatus.Running)
                throw new InvalidOperationException("يُحال إلى ضبط الجودة مشروع جارٍ فقط");
            if (project.QualityPhase != StudyQualityPhase.Execution)
                throw new InvalidOperationException(project.QualityPhase switch
                {
                    StudyQualityPhase.QualityControl => "المشروع عند ضبط الجودة مسبقاً",
                    StudyQualityPhase.Archived => "طُبعت مخططات المشروع وأُرشفت — تسليم المشروع قيد التوقيع",
                    _ => "اعتمد ضبط الجودة المشروع مسبقاً — الخطوة التالية الجدول الزمني لتنفيذ المشروع ثم الطباعة والأرشفة وتسليم المشروع"
                });
            var track = StudyRules.TrackOf(project.Request);
            if (!(await _kit.PlanAccessAsync(viewer, project)).Work)
                throw new UnauthorizedAccessException(StudyRules.PlanManagerOnly(track));
            if (!project.Stages.Any(s => !s.IsQualityControl && s.LinkedDocument == StudyLinkedDocument.None))
                throw new InvalidOperationException("لا مراحل عمل في المشروع — أضفها وأغلقها قبل الإحالة إلى ضبط الجودة");
            if (project.Stages.Any(s => !s.IsQualityControl && s.Status != StudyStageStatus.Closed))
                throw new InvalidOperationException("أغلق كل مراحل العمل قبل الإحالة إلى ضبط الجودة");
            var rows = await _approvals.GetForOwnerAsync(StudyEntityType.Project, project.Id);
            if (rows.Any(r => r.Decision == StudyDecision.Pending) && rows.All(r => r.Decision != StudyDecision.Rejected))
                throw new InvalidOperationException("تسليم المشروع قيد التوقيع");
            var quality = await _kit.QualityDepartmentsAsync(project.BranchId);
            if (quality.Count == 0)
                throw new InvalidOperationException(
                    "لا قسم لضبط الجودة في فرع الدراسة — امنح رئيسه صلاحية «التوقيع بصفة ضبط الجودة» أولاً");

            var now = DateTime.Now;
            // قسم ضبط الجودة مشارك في المشروع (مهام مراحله تُسند إليه وإلى مكاتبه وأعضائه)
            foreach (var departmentId in quality)
                if (!await _service.DepartmentParticipatesAsync(project.Id, departmentId))
                    project.Departments.Add(new ProjectDepartment { DepartmentId = departmentId, AddedByUserId = viewer.Id, AddedAt = now });
            project.QualityPhase = StudyQualityPhase.QualityControl;
            project.QualityReferredAt = now;
            // جولة جديدة: اعتماد سابق (قبل رفض تسليم المشروع) لا يبقى
            project.QualityApprovedByUserId = null;
            project.QualityApprovedAt = null;
            project.QualityBranchHeadApprovedAt = null;
            project.QualitySignatureId = null;
            project.UpdatedAt = now;
            // المرحلة الإلزامية «تقرير ضبط الجودة» ومهمة رفعه (2026-12-10): تُنشأ أول مرة، ويُعاد فتحها في كل إحالة فيُطلب تقرير جديد
            var (reportStage, reportTask, created) = QualityReports.StudyQualityReportRules.PrepareRound(project, quality, viewer.Id, now);
            await _service.UpdateAsync(project);

            await _kit.LogAsync(project.RequestId, StudyEntityType.Project, project.Id, StudyLogAction.Submitted,
                $"أحال المشروع {project.Code} إلى ضبط الجودة");
            await _kit.LogAsync(project.RequestId, StudyEntityType.Stage, reportStage.Id, created ? StudyLogAction.Created : StudyLogAction.Reopened,
                created ? $"أُنشئت المرحلة الإلزامية «{reportStage.Name}» ومهمة «{reportTask.Title}»"
                        : $"أُعيد فتح المرحلة الإلزامية «{reportStage.Name}» لجولة جودة جديدة — يُطلب تقرير جديد");
            await _kit.NotifyTaskAssignedAsync(reportTask, project.Code);
            await _kit.NotifyHoldersAsync(StudyPermissions.SignAsQualityControl, project.BranchId, null,
                "مشروع بانتظار ضبط الجودة",
                $"أُحيل المشروع {project.Code} — {project.Name} إلى ضبط الجودة: ارفع تقرير ضبط الجودة (PDF) في مرحلته الإلزامية وأضف ما يلزم من مراحل ومهام، ثم اعتمد الخطوة أو أعده إلى الأقسام",
                StudyEntityType.Project, project.Id);
            await _kit.NotifyProjectFollowersAsync(project, "أُحيل مشروع إلى ضبط الجودة", "أُغلقت مراحل العمل وأُحيل المشروع إلى ضبط الجودة");
            return await _support.DetailAsync(project.Id, viewer);
        }
    }
}
