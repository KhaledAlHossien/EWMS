using Application.DTOs.Response;
using Application.Interfaces;
using Domain.Entities.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Projects.Commands.ApproveQuality
{
    /// <summary>
    /// يعتمدها من يملك SignStudyAsQualityControl وهو من قسم ضبط الجودة، بعد إغلاق كل مراحل الجودة (مرحلة واحدة على الأقل — عمل الجودة إلزامي).
    /// يُحفظ معها نسخة توقيعه الحالية لحظتها (كتواقيع المستندات)، ثم يعود المشروع لمن يدير مراحل العمل ليطلب الإنجاز.
    /// </summary>
    public class ApproveStudyProjectQualityCommandHandler : IRequestHandler<ApproveStudyProjectQualityCommand, StudyProjectDto>
    {
        private readonly IStudyProjectService _service;
        private readonly IUserSignatureService _signatures;
        private readonly StudyKit _kit;
        private readonly StudyProjectSupport _support;

        public ApproveStudyProjectQualityCommandHandler(IStudyProjectService service, IUserSignatureService signatures, StudyKit kit, StudyProjectSupport support)
        {
            _service = service;
            _signatures = signatures;
            _kit = kit;
            _support = support;
        }

        public async Task<StudyProjectDto> Handle(ApproveStudyProjectQualityCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var project = await _support.LoadQualityStepAsync(request.Id, viewer);
            var quality = project.Stages.Where(s => s.IsQualityControl).ToList();
            if (quality.Count == 0)
                throw new InvalidOperationException("عمل ضبط الجودة إلزامي — أضف مراحله وأغلقها قبل الاعتماد");
            if (quality.Any(s => s.Status != StudyStageStatus.Closed))
                throw new InvalidOperationException("أغلق كل مراحل ضبط الجودة قبل الاعتماد");

            var now = DateTime.Now;
            project.QualityPhase = StudyQualityPhase.QualityApproved;
            project.QualityApprovedByUserId = viewer.Id;
            project.QualityApprovedAt = now;
            project.QualitySignatureId = await _signatures.GetCurrentIdAsync(viewer.Id);
            project.UpdatedAt = now;
            await _service.UpdateAsync(project);

            await _kit.LogAsync(project.RequestId, StudyEntityType.Project, project.Id, StudyLogAction.Approved,
                $"اعتمد ضبط الجودة المشروع {project.Code}");
            await _support.NotifyPlanManagersAsync(project, "اعتمد ضبط الجودة المشروع",
                $"اعتمد ضبط الجودة المشروع {project.Code} — {project.Name}: اطلب اعتماد الإنجاز");
            return await _support.DetailAsync(project.Id, viewer);
        }
    }
}
