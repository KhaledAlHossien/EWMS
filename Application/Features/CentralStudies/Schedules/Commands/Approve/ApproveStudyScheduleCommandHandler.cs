using Application.DTOs.Response;
using Application.Features.CentralStudies.Projects;
using Application.Interfaces;
using Domain.Entities.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Schedules.Commands.Approve
{
    /// <summary>
    /// توافق عليه إدارة التصميم (SignStudyAsDesignManagement، مشاريع فرعه) بعد تأكيده (قرار المستخدم 2026-12-10): يُحفظ من وافق ومتى
    /// ونسخة توقيعه الحالية لحظتها، ويبقى المشروع في الخطوة 4 بانتظار الطباعة والأرشفة. يُشعَر مكتب الطباعة والأرشفة أن يطبع المخططات،
    /// ورافعو المخطط ومن يدير مراحل العمل ومدير المشروع.
    /// </summary>
    public class ApproveStudyScheduleCommandHandler : IRequestHandler<ApproveStudyScheduleCommand, StudyProjectDto>
    {
        private readonly IStudyProjectService _service;
        private readonly IUserSignatureService _signatures;
        private readonly StudyKit _kit;
        private readonly StudyProjectSupport _projects;
        private readonly StudyScheduleSupport _support;

        public ApproveStudyScheduleCommandHandler(IStudyProjectService service, IUserSignatureService signatures, StudyKit kit,
            StudyProjectSupport projects, StudyScheduleSupport support)
        {
            _service = service;
            _signatures = signatures;
            _kit = kit;
            _projects = projects;
            _support = support;
        }

        public async Task<StudyProjectDto> Handle(ApproveStudyScheduleCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var project = await _support.LoadForDecisionAsync(request.ProjectId, viewer);

            var now = DateTime.Now;
            project.ScheduleApprovedByUserId = viewer.Id;
            project.ScheduleApprovedAt = now;
            project.ScheduleSignatureId = await _signatures.GetCurrentIdAsync(viewer.Id);
            project.UpdatedAt = now;
            await _service.UpdateAsync(project);

            await _kit.LogAsync(project.RequestId, StudyEntityType.Project, project.Id, StudyLogAction.Approved,
                $"وافقت إدارة التصميم على مخطط التنفيذ الزمني للمشروع {project.Code}");
            await _kit.NotifyHoldersAsync(StudyPermissions.ArchiveDrawings, project.BranchId, null, "مخططات مشروع جاهزة للطباعة والأرشفة",
                $"وافقت إدارة التصميم على مخطط التنفيذ الزمني للمشروع {project.Code} — {project.Name}: اطبع مخططاته وأرشفها ثم أكّد الخطوة",
                StudyEntityType.Project, project.Id, relatedEntityType: StudyKit.ArchiveNotice);
            await _support.NotifyUploadersAsync(project, "وافقت إدارة التصميم على مخطط التنفيذ الزمني",
                $"وافقت إدارة التصميم على مخطط التنفيذ الزمني للمشروع {project.Code} — {project.Name}: الخطوة التالية الطباعة والأرشفة");
            await _projects.NotifyPlanManagersAsync(project, "وافقت إدارة التصميم على مخطط التنفيذ الزمني",
                $"وافقت إدارة التصميم على مخطط التنفيذ الزمني للمشروع {project.Code} — {project.Name}: الخطوة التالية الطباعة والأرشفة ثم تسليم المشروع");
            return await _projects.DetailAsync(project.Id, viewer);
        }
    }
}
