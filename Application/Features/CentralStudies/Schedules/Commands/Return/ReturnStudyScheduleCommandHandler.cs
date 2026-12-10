using Application.DTOs.Response;
using Application.Features.CentralStudies.Projects;
using Application.Interfaces;
using Domain.Entities.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Schedules.Commands.Return
{
    /// <summary>
    /// تعيده إدارة التصميم (SignStudyAsDesignManagement، مشاريع فرعه) قبل موافقتها: يعود المشروع إلى الخطوة 3 (بانتظار مخطط التنفيذ
    /// الزمني) مع السبب، وتبقى الملفات ليستبدلها التخطيط ثم يؤكد من جديد. يُشعَر رافعو المخطط ومن يدير مراحل العمل ومدير المشروع.
    /// </summary>
    public class ReturnStudyScheduleCommandHandler : IRequestHandler<ReturnStudyScheduleCommand, StudyProjectDto>
    {
        private readonly IStudyProjectService _service;
        private readonly StudyKit _kit;
        private readonly StudyProjectSupport _projects;
        private readonly StudyScheduleSupport _support;

        public ReturnStudyScheduleCommandHandler(IStudyProjectService service, StudyKit kit, StudyProjectSupport projects, StudyScheduleSupport support)
        {
            _service = service;
            _kit = kit;
            _projects = projects;
            _support = support;
        }

        public async Task<StudyProjectDto> Handle(ReturnStudyScheduleCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var project = await _support.LoadForDecisionAsync(request.ProjectId, viewer);
            var reason = request.Reason.Trim();

            var now = DateTime.Now;
            project.QualityPhase = StudyQualityPhase.QualityApproved;
            project.ScheduleReturnedAt = now;
            project.ScheduleReturnReason = reason;
            project.UpdatedAt = now;
            await _service.UpdateAsync(project);

            await _kit.LogAsync(project.RequestId, StudyEntityType.Project, project.Id, StudyLogAction.Rejected,
                $"أعادت إدارة التصميم مخطط التنفيذ الزمني للمشروع {project.Code} إلى التخطيط", reason);
            await _support.NotifyUploadersAsync(project, "أعادت إدارة التصميم مخطط التنفيذ الزمني",
                $"أعادت إدارة التصميم مخطط التنفيذ الزمني للمشروع {project.Code} — {project.Name}: {reason} — استبدله ثم أكّده من جديد");
            await _projects.NotifyPlanManagersAsync(project, "أعادت إدارة التصميم مخطط التنفيذ الزمني",
                $"أعادت إدارة التصميم مخطط التنفيذ الزمني للمشروع {project.Code} — {project.Name}: {reason}");
            return await _projects.DetailAsync(project.Id, viewer);
        }
    }
}
