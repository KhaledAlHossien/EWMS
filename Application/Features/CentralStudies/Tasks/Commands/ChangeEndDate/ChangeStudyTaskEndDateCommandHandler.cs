using Application.DTOs.Response.CentralStudies;
using Application.Features.CentralStudies.Stages;
using Application.Interfaces.CentralStudies;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Tasks.Commands.ChangeEndDate
{
    public class ChangeStudyTaskEndDateCommandHandler : IRequestHandler<ChangeStudyTaskEndDateCommand, StageTaskDto>
    {
        private readonly IStudyStageService _service;
        private readonly IStudyProjectService _projects;
        private readonly StudyKit _kit;
        private readonly StudyStageSupport _support;

        public ChangeStudyTaskEndDateCommandHandler(IStudyStageService service, IStudyProjectService projects, StudyKit kit, StudyStageSupport support)
        {
            _service = service;
            _projects = projects;
            _kit = kit;
            _support = support;
        }

        public async Task<StageTaskDto> Handle(ChangeStudyTaskEndDateCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var task = await _service.GetTaskAsync(request.Id) ?? throw new KeyNotFoundException("المهمة غير موجودة");
            StudyRules.EnsureInScope(viewer, task.Stage.Project.BranchId);
            StudyRules.EnsureCanManageStageTasks(viewer, task.Stage);
            await _kit.EnsureCanManageStageAsync(viewer, task.Stage.Project, task.Stage.IsQualityControl);
            StudyStageSupport.EnsureOpen(task.Stage.Project);
            StudyStageSupport.EnsureStageOpen(task.Stage);
            if (task.Status == StudyTaskStatus.Done) throw new InvalidOperationException("المهمة منجزة — لا يُعدَّل تاريخ نهايتها");
            var (oldEnd, newEnd) = (task.PlannedEndDate, request.Dto.EndDate.Date);
            StudyEndDateRules.EnsureValid(oldEnd, newEnd, task.PlannedStartDate);

            task.PlannedEndDate = newEnd;
            task.UpdatedAt = DateTime.Now;
            _projects.AddEndDateChange(StudyEndDateRules.Change(viewer, task.Stage.ProjectId, StudyEntityType.Task, task.Id,
                task.Title, oldEnd, newEnd, request.Dto.Reason));
            await _service.UpdateTaskAsync(task, request.Dto.RowVersion);
            await _support.LogAsync(task.Stage.ProjectId, StudyEntityType.Task, task.Id, StudyLogAction.Edited,
                $"عدّل تاريخ نهاية المهمة «{task.Title}»", StudyEndDateRules.Describe(oldEnd, newEnd, request.Dto.Reason));
            return await _support.TaskDetailAsync(task.Id, viewer);
        }
    }
}
