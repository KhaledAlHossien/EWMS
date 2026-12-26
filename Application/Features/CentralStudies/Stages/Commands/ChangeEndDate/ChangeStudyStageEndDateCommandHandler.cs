using Application.DTOs.Response.CentralStudies;
using Application.Interfaces.CentralStudies;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Stages.Commands.ChangeEndDate
{
    public class ChangeStudyStageEndDateCommandHandler : IRequestHandler<ChangeStudyStageEndDateCommand, ProjectStageDto>
    {
        private readonly IStudyStageService _service;
        private readonly IStudyProjectService _projects;
        private readonly StudyKit _kit;
        private readonly StudyStageSupport _support;

        public ChangeStudyStageEndDateCommandHandler(IStudyStageService service, IStudyProjectService projects, StudyKit kit, StudyStageSupport support)
        {
            _service = service;
            _projects = projects;
            _kit = kit;
            _support = support;
        }

        public async Task<ProjectStageDto> Handle(ChangeStudyStageEndDateCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var stage = await _support.LoadStageAsync(request.Id, viewer);
            StudyStageSupport.EnsureOpen(stage.Project);
            StudyRules.EnsureWorkStage(stage, "يُعدَّل تاريخ نهايتها");
            StudyStageSupport.EnsureStageOpen(stage);
            await _kit.EnsureCanManageStageAsync(viewer, stage.Project, stage.IsQualityControl);
            var (oldEnd, newEnd) = (stage.PlannedEndDate, request.Dto.EndDate.Date);
            StudyEndDateRules.EnsureValid(oldEnd, newEnd, stage.PlannedStartDate);

            stage.PlannedEndDate = newEnd;
            _projects.AddEndDateChange(StudyEndDateRules.Change(viewer, stage.ProjectId, StudyEntityType.Stage, stage.Id,
                stage.Name, oldEnd, newEnd, request.Dto.Reason));
            await _service.UpdateStageAsync(stage, request.Dto.RowVersion);

            var details = StudyEndDateRules.Describe(oldEnd, newEnd, request.Dto.Reason);
            await _support.LogAsync(stage.ProjectId, StudyEntityType.Stage, stage.Id, StudyLogAction.Edited,
                $"عدّل تاريخ نهاية المرحلة «{stage.Name}»", details);
            var dto = await _support.StageDetailAsync(stage.Id, viewer);
            await _kit.NotifyProjectFollowersAsync(stage.Project, "تغيّر تاريخ نهاية مرحلة", $"المرحلة «{stage.Name}»: {details}");
            return dto;
        }
    }
}
