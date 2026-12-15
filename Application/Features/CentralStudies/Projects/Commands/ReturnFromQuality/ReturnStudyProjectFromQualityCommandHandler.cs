using Application.DTOs.Response.CentralStudies;
using Application.Interfaces.CentralStudies;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Projects.Commands.ReturnFromQuality
{
    /// <summary>
    /// يعيده من يملك SignStudyAsQualityControl وهو من قسم ضبط الجودة: يعود المشروع إلى عمل الأقسام (تُضاف مراحل عمل أو تُفتح آخرها
    /// للتصحيح)، وتبقى مراحل الجودة كما هي ليكمل عليها بعد الإحالة التالية.
    /// </summary>
    public class ReturnStudyProjectFromQualityCommandHandler : IRequestHandler<ReturnStudyProjectFromQualityCommand, StudyProjectDto>
    {
        private readonly IStudyProjectService _service;
        private readonly StudyKit _kit;
        private readonly StudyProjectSupport _support;

        public ReturnStudyProjectFromQualityCommandHandler(IStudyProjectService service, StudyKit kit, StudyProjectSupport support)
        {
            _service = service;
            _kit = kit;
            _support = support;
        }

        public async Task<StudyProjectDto> Handle(ReturnStudyProjectFromQualityCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var project = await _support.LoadQualityStepAsync(request.Id, viewer);
            var reason = request.Reason.Trim();

            var now = DateTime.Now;
            project.QualityPhase = StudyQualityPhase.Execution;
            project.QualityReturnedAt = now;
            project.QualityReturnReason = reason;
            project.UpdatedAt = now;
            await _service.UpdateAsync(project);

            await _kit.LogAsync(project.RequestId, StudyEntityType.Project, project.Id, StudyLogAction.Rejected,
                $"أعاد ضبط الجودة المشروع {project.Code} إلى الأقسام", reason);
            await _support.NotifyPlanManagersAsync(project, "أعاد ضبط الجودة المشروع إلى الأقسام",
                $"أعاد ضبط الجودة المشروع {project.Code} — {project.Name}: {reason}");
            await _kit.NotifyProjectFollowersAsync(project, "أعاد ضبط الجودة المشروع إلى الأقسام", reason);
            return await _support.DetailAsync(project.Id, viewer);
        }
    }
}
