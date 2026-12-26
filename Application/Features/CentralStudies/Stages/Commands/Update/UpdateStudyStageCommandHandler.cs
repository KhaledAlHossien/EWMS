using Application.DTOs.Response.CentralStudies;
using Application.Interfaces.CentralStudies;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Stages.Commands.Update
{
    public class UpdateStudyStageCommandHandler : IRequestHandler<UpdateStudyStageCommand, ProjectStageDto>
    {
        private readonly IStudyStageService _service;
        private readonly StudyKit _kit;
        private readonly StudyStageSupport _support;

        public UpdateStudyStageCommandHandler(IStudyStageService service, StudyKit kit, StudyStageSupport support)
        {
            _service = service;
            _kit = kit;
            _support = support;
        }

        public async Task<ProjectStageDto> Handle(UpdateStudyStageCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var stage = await _support.LoadStageAsync(request.Id, viewer);
            StudyStageSupport.EnsureOpen(stage.Project);
            StudyRules.EnsureWorkStage(stage, "تُعدَّل");
            await _kit.EnsureCanManageStageAsync(viewer, stage.Project, stage.IsQualityControl);
            var stages = await _service.GetStagesAsync(stage.ProjectId);
            var name = StudyStageSupport.EnsureUniqueName(request.Dto.Name, stages, stage.Id);
            // السقف مع مراحل إصدار المرحلة نفسها: مراحل V1 لا تأخذ من أوزان V2
            StudyRules.EnsureWeightTotal(stages.Where(s => s.Id != stage.Id && StudyRules.InCurrentVersion(s, stage.ProjectVersion)).Select(s => s.Weight),
                request.Dto.Weight, stage.Weight, StudyRules.StageWeightsName);
            if (stage.IsQualityReport && name != stage.Name)
                throw new InvalidOperationException(QualityReports.StudyQualityReportRules.StageNameFixed);
            var responsible = await _support.ResolveResponsibleAsync(request.Dto.ResponsibleDepartmentId, stage.Project, stage.IsQualityControl, viewer);

            var oldName = stage.Name;
            var oldResponsible = stage.ResponsibleDepartmentId;
            stage.Name = name;
            stage.Weight = request.Dto.Weight;
            stage.PlannedStartDate = request.Dto.PlannedStartDate?.Date;
            stage.PlannedEndDate = request.Dto.PlannedEndDate?.Date;
            stage.ResponsibleDepartmentId = responsible;
            if (stage.Status != StudyStageStatus.Closed)
            {
                stage.ActualStartDate = request.Dto.ActualStartDate?.Date ?? stage.ActualStartDate;
                if (request.Dto.Status is int status)
                {
                    stage.Status = (StudyStageStatus)status;
                    if (stage.Status == StudyStageStatus.InProgress) stage.ActualStartDate ??= DateTime.Today;
                }
            }
            await _service.UpdateStageAsync(stage, request.Dto.RowVersion);
            await _support.LogAsync(stage.ProjectId, StudyEntityType.Stage, stage.Id, StudyLogAction.Edited, oldName == stage.Name ? $"عدّل المرحلة «{stage.Name}»" : $"عدّل المرحلة «{oldName}» ← «{stage.Name}»");
            // نُقلت المرحلة إلى قسم آخر: يُشعر القسم الجديد
            if (responsible is int department && department != oldResponsible)
                await _kit.NotifyStageAssignedAsync(stage.Project, stage, department);
            var dto = await _support.StageDetailAsync(stage.Id, viewer);
            if (responsible != oldResponsible)
                await _kit.NotifyProjectFollowersAsync(stage.Project, "نُقلت مرحلة إلى قسم آخر",
                    $"المرحلة «{stage.Name}» — القسم المسؤول الآن: {dto.ResponsibleDepartmentName ?? "بلا قسم"}");
            return dto;
        }
    }
}
