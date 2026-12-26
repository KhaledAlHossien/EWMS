using Application.DTOs.Response.CentralStudies;
using Application.Interfaces.CentralStudies;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Stages.Commands.Close
{
    public class CloseStudyStageCommandHandler : IRequestHandler<CloseStudyStageCommand, ProjectStageDto>
    {
        private readonly IStudyStageService _service;
        private readonly StudyKit _kit;
        private readonly StudyStageSupport _support;
        private readonly QualityReports.StudyQualityReportSupport _reports;

        public CloseStudyStageCommandHandler(IStudyStageService service, StudyKit kit, StudyStageSupport support,
            QualityReports.StudyQualityReportSupport reports)
        {
            _reports = reports;
            _service = service;
            _kit = kit;
            _support = support;
        }

        public async Task<ProjectStageDto> Handle(CloseStudyStageCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var stage = await _support.LoadStageAsync(request.Id, viewer);
            StudyStageSupport.EnsureOpen(stage.Project);
            StudyStageSupport.EnsureStageOpen(stage);
            await _kit.EnsureCanManageStageAsync(viewer, stage.Project, stage.IsQualityControl);
            var stages = await _service.GetStagesAsync(stage.ProjectId);
            if (stages.Any(s => s.SortOrder < stage.SortOrder && s.Status != StudyStageStatus.Closed))
                throw new InvalidOperationException("المراحل متتالية — أغلق المراحل السابقة أولاً");
            if (stage.Tasks.Any(t => t.Status != StudyTaskStatus.Done))
                throw new InvalidOperationException("في المرحلة مهام غير منجزة");
            if (stage.IsQualityReport && !await _reports.HasCurrentAsync(stage.Project))
                throw new InvalidOperationException(QualityReports.StudyQualityReportRules.NeedsReport);

            stage.Status = StudyStageStatus.Closed;
            stage.ClosedByUserId = viewer.Id;
            stage.ClosedAt = DateTime.Now;
            stage.ActualStartDate ??= stage.Tasks.Min(t => t.ActualStartDate) ?? DateTime.Today;
            stage.ActualEndDate ??= DateTime.Today;
            await _service.UpdateStageAsync(stage);
            await _support.LogAsync(stage.ProjectId, StudyEntityType.Stage, stage.Id, StudyLogAction.Closed, $"أغلق المرحلة «{stage.Name}»");
            var progress = StudyRules.ProjectProgress(await _service.GetStagesAsync(stage.ProjectId), stage.Project.Version);
            await _kit.NotifyProjectFollowersAsync(stage.Project, "أُنجزت مرحلة في مشروع دراسات",
                $"أُغلقت المرحلة «{stage.Name}» — تقدّم المشروع {progress:0.#}٪");
            return await _support.StageDetailAsync(stage.Id, viewer);
        }
    }
}
