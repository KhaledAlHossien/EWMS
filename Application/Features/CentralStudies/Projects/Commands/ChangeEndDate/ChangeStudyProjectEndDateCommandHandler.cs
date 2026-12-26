using Application.DTOs.Response.CentralStudies;
using Application.Interfaces.CentralStudies;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Projects.Commands.ChangeEndDate
{
    public class ChangeStudyProjectEndDateCommandHandler : IRequestHandler<ChangeStudyProjectEndDateCommand, StudyProjectDto>
    {
        private readonly IStudyProjectService _service;
        private readonly StudyKit _kit;
        private readonly StudyProjectSupport _support;

        public ChangeStudyProjectEndDateCommandHandler(IStudyProjectService service, StudyKit kit, StudyProjectSupport support)
        {
            _service = service;
            _kit = kit;
            _support = support;
        }

        public async Task<StudyProjectDto> Handle(ChangeStudyProjectEndDateCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var project = await _support.LoadAsync(request.Id, viewer);
            StudyProjectSupport.EnsureOpen(project);
            if (!(await _kit.PlanAccessAsync(viewer, project)).Work)
                throw new UnauthorizedAccessException(StudyRules.PlanManagerOnly(StudyRules.TrackOf(project.Request)));
            var (oldEnd, newEnd) = (project.PlannedEndDate, request.Dto.EndDate.Date);
            StudyEndDateRules.EnsureValid(oldEnd, newEnd, project.PlannedStartDate);

            project.PlannedEndDate = newEnd;
            // تاريخ نهاية جديد = تذكيرا اقتراب النهاية من جديد
            project.EndIn14NotifiedAt = project.EndIn3NotifiedAt = null;
            project.UpdatedAt = DateTime.Now;
            _service.AddEndDateChange(StudyEndDateRules.Change(viewer, project.Id, StudyEntityType.Project, project.Id,
                $"{project.Code} — {project.Name}", oldEnd, newEnd, request.Dto.Reason));
            await _service.UpdateAsync(project, request.Dto.RowVersion);

            var details = StudyEndDateRules.Describe(oldEnd, newEnd, request.Dto.Reason);
            await _kit.LogAsync(project.RequestId, StudyEntityType.Project, project.Id, StudyLogAction.Edited,
                $"عدّل تاريخ نهاية المشروع {project.Code}", details);
            await _support.NotifyPlanManagersAsync(project, "تغيّر تاريخ نهاية مشروع دراسات", $"{project.Code} — {project.Name}: {details}");
            await _kit.NotifyBranchHeadsAsync(project, "تغيّر تاريخ نهاية مشروع دراسات", details);
            await _kit.NotifyProjectFollowersAsync(project, "تغيّر تاريخ نهاية مشروع دراسات", details);
            return await _support.DetailAsync(project.Id, viewer);
        }
    }
}
