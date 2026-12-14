using Application.DTOs.Response.CentralStudies;
using Application.Interfaces.CentralStudies;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Stages.Commands.Reorder
{
    public class ReorderStudyStagesCommandHandler : IRequestHandler<ReorderStudyStagesCommand, List<ProjectStageDto>>
    {
        private readonly IStudyStageService _service;
        private readonly StudyKit _kit;
        private readonly StudyStageSupport _support;

        public ReorderStudyStagesCommandHandler(IStudyStageService service, StudyKit kit, StudyStageSupport support)
        {
            _service = service;
            _kit = kit;
            _support = support;
        }

        public async Task<List<ProjectStageDto>> Handle(ReorderStudyStagesCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var project = await _support.LoadProjectAsync(request.ProjectId, viewer);
            StudyStageSupport.EnsureOpen(project);
            // يرتّب كلٌّ مراحل خطوته: في عمل الأقسام مراحل العمل، وعند ضبط الجودة مراحل الجودة؛ ترتيب الأخرى لا يتغير
            if (StudyRules.AwaitingBranchHeadQuality(project))
                throw new InvalidOperationException(StudyRules.AwaitingBranchHeadQualityMessage);
            var quality = StudyRules.NewStageIsQuality(project.QualityPhase)
                ?? throw new InvalidOperationException("اعتمد ضبط الجودة المشروع — لا تُعدَّل مراحله (رفض تسليم المشروع يعيده إلى الأقسام)");
            await _kit.EnsureCanManageStageAsync(viewer, project, quality);
            var stages = await _service.GetStagesAsync(project.Id);
            if (request.StageIds.Count != stages.Count || request.StageIds.Distinct().Count() != stages.Count
                || stages.Any(s => !request.StageIds.Contains(s.Id)))
                throw new ArgumentException("أرسل كل مراحل المشروع بالترتيب الجديد");

            var ordered = request.StageIds.Select(id => stages.First(s => s.Id == id)).ToList();
            // مراحل الجودة آخر المشروع، ولا يحرّك أحد مراحل الخطوة الأخرى
            var firstQuality = ordered.FindIndex(s => s.IsQualityControl);
            if (firstQuality >= 0 && ordered.Skip(firstQuality).Any(s => !s.IsQualityControl))
                throw new InvalidOperationException("مراحل ضبط الجودة تبقى بعد مراحل العمل");
            if (!stages.Where(s => s.IsQualityControl != quality).Select(s => s.Id)
                    .SequenceEqual(ordered.Where(s => s.IsQualityControl != quality).Select(s => s.Id)))
                throw new InvalidOperationException(quality
                    ? "يرتّب ضبط الجودة مراحله فقط — ترتيب مراحل العمل لا يتغير"
                    : "ترتيب مراحل ضبط الجودة لا يتغير من هنا");
            // المراحل متتالية: لا تسبق مرحلة مفتوحة مرحلة مغلقة من نوعها (مرحلة عمل بعد إعادة الجودة تسبق مراحل جودة مغلقة)
            foreach (var part in new[] { false, true })
            {
                var kind = ordered.Where(s => s.IsQualityControl == part).ToList();
                var firstOpen = kind.FindIndex(s => s.Status != StudyStageStatus.Closed);
                if (firstOpen >= 0 && kind.Skip(firstOpen).Any(s => s.Status == StudyStageStatus.Closed))
                    throw new InvalidOperationException("المراحل المغلقة تبقى قبل المفتوحة — المراحل متتالية");
            }

            for (var i = 0; i < ordered.Count; i++) ordered[i].SortOrder = i + 1;
            await _service.SaveAsync();
            await _support.LogAsync(project.Id, StudyEntityType.Project, project.Id, StudyLogAction.Edited, $"أعاد ترتيب مراحل المشروع {project.Code}");
            var visible = await _support.VisibleStagesAsync(project, await _service.GetStagesAsync(project.Id), viewer);
            var access = await _kit.PlanAccessAsync(viewer, project);
            return visible.Select(s => _support.StageDto(s, project, viewer, access)).ToList();
        }
    }
}
