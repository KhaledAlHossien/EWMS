using Application.DTOs.Response.CentralStudies;
using Application.Interfaces.CentralStudies;
using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;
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
            // نوع المرحلة من خطوة المشروع (2026-12-01): في عمل الأقسام مرحلة عمل لمن يدير خطة المشروع بحسب مساره،
            // وعند ضبط الجودة مرحلة جودة لقسمه وحده؛ بعد اعتماد الجودة لا إضافة. الاسم يكتبه المضيف (لا أنواع مراحل ثابتة)
            if (StudyRules.AwaitingBranchHeadQuality(project))
                throw new InvalidOperationException(StudyRules.AwaitingBranchHeadQualityMessage);
            var quality = StudyRules.NewStageIsQuality(project.QualityPhase)
                ?? throw new InvalidOperationException("اعتمد ضبط الجودة المشروع — لا تُضاف مراحل (رفض تسليم المشروع يعيده إلى الأقسام)");
            await _kit.EnsureCanManageStageAsync(viewer, project, quality);
            var name = StudyStageSupport.EnsureUniqueName(request.Dto.Name, project.Stages);
            var responsible = await _support.ResolveResponsibleAsync(request.Dto.ResponsibleDepartmentId, project, quality, viewer);
            StudyRules.EnsureWeightTotal(project.Stages.Where(s => StudyRules.InCurrentVersion(s, project.Version)).Select(s => s.Weight),
                request.Dto.Weight, 0, StudyRules.StageWeightsName);

            // مراحل الجودة آخر المشروع دائماً: مرحلة العمل (بعد إعادة الجودة المشروعَ) تُدرج قبل أولاها
            var sortOrder = project.Stages.Count == 0 ? 1 : project.Stages.Max(s => s.SortOrder) + 1;
            var qualityStages = project.Stages.Where(s => s.IsQualityControl).ToList();
            if (!quality && qualityStages.Count > 0)
            {
                sortOrder = qualityStages.Min(s => s.SortOrder);
                foreach (var later in project.Stages.Where(s => s.SortOrder >= sortOrder)) later.SortOrder++;
            }

            var stage = new ProjectStage
            {
                ProjectId = project.Id,
                Name = name,
                LinkedDocument = StudyLinkedDocument.None,
                IsQualityControl = quality,
                ProjectVersion = project.Version,
                SortOrder = sortOrder,
                Weight = request.Dto.Weight,
                PlannedStartDate = request.Dto.PlannedStartDate?.Date,
                PlannedEndDate = request.Dto.PlannedEndDate?.Date,
                ActualStartDate = request.Dto.ActualStartDate?.Date,
                ResponsibleDepartmentId = responsible,
                Status = (StudyStageStatus?)request.Dto.Status ?? StudyStageStatus.NotStarted
            };
            await _service.AddStageAsync(stage);
            await _support.LogAsync(project.Id, StudyEntityType.Stage, stage.Id, StudyLogAction.Created, quality ? $"أضاف مرحلة ضبط الجودة «{stage.Name}» إلى المشروع {project.Code}" : $"أضاف المرحلة «{stage.Name}» إلى المشروع {project.Code}");
            if (responsible is int department) await _kit.NotifyStageAssignedAsync(project, stage, department);
            var dto = await _support.StageDetailAsync(stage.Id, viewer);
            await _kit.NotifyProjectFollowersAsync(project, quality ? "مرحلة ضبط جودة جديدة في مشروع" : "مرحلة جديدة في مشروع دراسات",
                $"أُضيفت المرحلة «{stage.Name}»" + (dto.ResponsibleDepartmentName is { } d ? $" — القسم المسؤول: {d}" : string.Empty));
            return dto;
        }
    }
}
