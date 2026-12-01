using Application.DTOs.Response;
using Application.Interfaces;
using Domain.Entities.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Stages.Commands.Create
{
    public class CreateStudyStageCommandHandler : IRequestHandler<CreateStudyStageCommand, ProjectStageDto>
    {
        private readonly IStudyStageService _service;
        private readonly StudyKit _kit;
        private readonly StudyStageSupport _support;

        public CreateStudyStageCommandHandler(IStudyStageService service, StudyKit kit, StudyStageSupport support)
        {
            _service = service;
            _kit = kit;
            _support = support;
        }

        public async Task<ProjectStageDto> Handle(CreateStudyStageCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var project = await _support.LoadProjectAsync(request.Dto.ProjectId, viewer);
            StudyStageSupport.EnsureOpen(project);
            // مرحلة عمل باسم يكتبه من يدير خطة المشروع بحسب مساره (لا أنواع مراحل ثابتة — 2026-12-01)
            await _kit.EnsureManagesPlanAsync(viewer, project);
            var name = StudyStageSupport.EnsureUniqueName(request.Dto.Name, project.Stages);
            var responsible = await _support.ResolveResponsibleAsync(request.Dto.ResponsibleDepartmentId, project);

            var stage = new ProjectStage
            {
                ProjectId = project.Id,
                Name = name,
                LinkedDocument = StudyLinkedDocument.None,
                SortOrder = project.Stages.Count == 0 ? 1 : project.Stages.Max(s => s.SortOrder) + 1,
                Weight = request.Dto.Weight,
                PlannedStartDate = request.Dto.PlannedStartDate?.Date,
                PlannedEndDate = request.Dto.PlannedEndDate?.Date,
                ActualStartDate = request.Dto.ActualStartDate?.Date,
                ResponsibleDepartmentId = responsible,
                Status = (StudyStageStatus?)request.Dto.Status ?? StudyStageStatus.NotStarted
            };
            await _service.AddStageAsync(stage);
            await _support.LogAsync(project.Id, StudyEntityType.Stage, stage.Id, StudyLogAction.Created, $"أضاف المرحلة «{stage.Name}» إلى المشروع {project.Code}");
            return await _support.StageDetailAsync(stage.Id, viewer);
        }
    }
}
