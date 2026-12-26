using Application.DTOs.Response.CentralStudies;
using Application.Features.EngineeringSupervision;
using Application.Interfaces.CentralStudies;
using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Projects.Commands.Reopen
{
    public class ReopenStudyProjectCommandHandler : IRequestHandler<ReopenStudyProjectCommand, StudyProjectDto>
    {
        private readonly IStudyProjectService _service;
        private readonly StudyKit _kit;
        private readonly StudyProjectSupport _support;
        private readonly SupervisionStudyNotices _supervision;

        public ReopenStudyProjectCommandHandler(IStudyProjectService service, StudyKit kit, StudyProjectSupport support, SupervisionStudyNotices supervision)
        {
            _service = service;
            _kit = kit;
            _support = support;
            _supervision = supervision;
        }

        public async Task<StudyProjectDto> Handle(ReopenStudyProjectCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            StudyRules.Require(viewer, StudyPermissions.ReopenProject, "يعيد فتح المشروع المسلَّم من يملك صلاحية إعادة فتحه");
            var project = await _support.LoadAsync(request.Id, viewer);
            if (project.Status != StudyProjectStatus.Completed)
                throw new InvalidOperationException("يُعاد فتح المشروع المكتمل (المسلَّم) فقط");

            var now = DateTime.Now;
            var reason = request.Dto.Reason.Trim();
            var version = Math.Max(project.Version, 1) + 1;
            _service.AddRevision(new StudyProjectRevision
            {
                ProjectId = project.Id,
                Version = version,
                Reason = reason,
                ReopenedByUserId = viewer.Id,
                ReopenedAt = now,
                PreviousPlannedEndDate = project.PlannedEndDate,
                PreviousActualEndDate = project.ActualEndDate
            });
            StudyRules.Reopen(project, version, request.Dto.PlannedEndDate, now);
            await _service.UpdateAsync(project);

            var label = $"{project.Code} — {project.Name}";
            var message = $"أُعيد فتح المشروع {label} كإصدار V{version}: {reason} — مراحل العمل للأقسام المشاركة ثم ضبط الجودة. النهاية المخططة {project.PlannedEndDate:yyyy/MM/dd}";
            await _kit.LogAsync(project.RequestId, StudyEntityType.Project, project.Id, StudyLogAction.Reactivated,
                $"أعاد فتح المشروع {project.Code} كإصدار V{version}", reason);
            await _support.NotifyPlanManagersAsync(project, "أُعيد فتح مشروع دراسات", message);
            // الأقسام المشاركة: من يدير مهام مراحلها (CreateStudyTask في كل قسم)
            foreach (var departmentId in (await _service.GetTeamAsync(project.Id)).Select(d => d.DepartmentId).Distinct())
                await _kit.NotifyHoldersAsync("CreateStudyTask", project.BranchId, departmentId, "أُعيد فتح مشروع دراسات", message,
                    StudyEntityType.Project, project.Id);
            await _kit.NotifyBranchHeadsAsync(project, "أُعيد فتح مشروع دراسات", $"إصدار V{version}: {reason}");
            await _kit.NotifyProjectFollowersAsync(project, "أُعيد فتح مشروع دراسات", $"إصدار V{version}: {reason}");
            await _supervision.ReopenedAsync(project, reason);
            return await _support.DetailAsync(project.Id, viewer);
        }
    }
}
