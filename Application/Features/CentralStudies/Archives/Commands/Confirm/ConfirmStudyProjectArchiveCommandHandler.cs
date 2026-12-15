using Application.DTOs.Response.CentralStudies;
using Application.Features.CentralStudies.Projects;
using Application.Features.CentralStudies.Schedules;
using Application.Interfaces.CentralStudies;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Archives.Commands.Confirm
{
    /// <summary>
    /// يؤكده مكتب الطباعة والأرشفة بعد اعتماد الجدول الزمني لتنفيذ المشروع: يُحفظ من أكّده ومتى (الخطوة 5)، ويُشعَر من يؤكد تسليم المشروع
    /// (ConfirmStudyProjectHandover في فرع المشروع: الديوان والتنسيق والارتباط — 2026-12-10، بدل سطور التوقيع).
    /// </summary>
    public class ConfirmStudyProjectArchiveCommandHandler : IRequestHandler<ConfirmStudyProjectArchiveCommand, StudyProjectArchiveDto>
    {
        private readonly IStudyProjectService _service;
        private readonly IStudyApprovalService _approvals;
        private readonly StudyKit _kit;
        private readonly StudyProjectSupport _projects;
        private readonly StudyArchiveSupport _support;

        public ConfirmStudyProjectArchiveCommandHandler(IStudyProjectService service, IStudyApprovalService approvals, StudyKit kit,
            StudyProjectSupport projects, StudyArchiveSupport support)
        {
            _service = service;
            _approvals = approvals;
            _kit = kit;
            _projects = projects;
            _support = support;
        }

        public async Task<StudyProjectArchiveDto> Handle(ConfirmStudyProjectArchiveCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            StudyRules.Require(viewer, StudyPermissions.ArchiveDrawings, "يؤكد الطباعة والأرشفة مكتب الطباعة والأرشفة");
            var project = await _projects.LoadAsync(request.ProjectId, viewer);
            StudyArchiveRules.EnsureConfirmAllowed(project);
            var rows = await _approvals.GetForOwnerAsync(StudyEntityType.Project, project.Id);
            if (StudyScheduleRules.IsHandoverPending(rows.Select(r => r.Decision)))
                throw new InvalidOperationException("تسليم المشروع قيد التوقيع مسبقاً");

            var now = DateTime.Now;
            project.QualityPhase = StudyQualityPhase.Archived;
            project.ArchivedByUserId = viewer.Id;
            project.ArchivedAt = now;
            project.UpdatedAt = now;
            await _service.UpdateAsync(project);

            await _kit.LogAsync(project.RequestId, StudyEntityType.Project, project.Id, StudyLogAction.Submitted,
                $"أكّد طباعة مخططات المشروع {project.Code} وأرشفتها — المشروع بانتظار تأكيد تسليمه");
            await _kit.NotifyHoldersAsync(StudyPermissions.ConfirmHandover, project.BranchId, null, "مشروع بانتظار تأكيد تسليمه",
                $"طُبعت مخططات المشروع {project.Code} — {project.Name} وأُرشفت: أكّد تسليم المشروع",
                StudyEntityType.Project, project.Id, relatedEntityType: StudyKit.HandoverNotice);
            await _kit.NotifyProjectFollowersAsync(project, "طُبعت مخططات مشروع وأُرشفت", "المشروع بانتظار تأكيد تسليمه");
            return await _support.DetailAsync(project, viewer);
        }
    }
}
