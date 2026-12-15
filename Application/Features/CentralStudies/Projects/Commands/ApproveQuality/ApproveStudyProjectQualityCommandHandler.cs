using Application.DTOs.Response.CentralStudies;
using Application.Interfaces.CentralStudies;
using Application.Interfaces.Identity;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Projects.Commands.ApproveQuality
{
    /// <summary>
    /// يعتمدها من يملك SignStudyAsQualityControl وهو من قسم ضبط الجودة، بعد إغلاق كل مراحل الجودة (مرحلة واحدة على الأقل — عمل الجودة إلزامي)
    /// وبتقرير الجولة الحالية. يُحفظ معها نسخة توقيعه الحالية لحظتها، ويُوقَّع سطره في «اعتماد ضبط الجودة»، ثم ينتظر المشروع توقيع
    /// رئيس الفرع وهو في الخطوة 2 (مراحله مقفلة) — قرار المستخدم 2026-12-12. توقيع رئيس الفرع (StudyQualityApprovalSupport) ينقله إلى
    /// الجدول الزمني لتنفيذ المشروع ويُشعر من بعده، ورفضه يعيده إلى الجودة.
    /// </summary>
    public class ApproveStudyProjectQualityCommandHandler : IRequestHandler<ApproveStudyProjectQualityCommand, StudyProjectDto>
    {
        private readonly IStudyProjectService _service;
        private readonly IUserSignatureService _signatures;
        private readonly StudyKit _kit;
        private readonly StudyProjectSupport _support;
        private readonly StudyQualityApprovalSupport _approval;
        private readonly QualityReports.StudyQualityReportSupport _reports;

        public ApproveStudyProjectQualityCommandHandler(IStudyProjectService service, IUserSignatureService signatures, StudyKit kit,
            StudyProjectSupport support, StudyQualityApprovalSupport approval, QualityReports.StudyQualityReportSupport reports)
        {
            _reports = reports;
            _service = service;
            _signatures = signatures;
            _kit = kit;
            _support = support;
            _approval = approval;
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
            // تقرير الجولة الحالية إلزامي (2026-12-10)
            if (!quality.Any(s => s.IsQualityReport) || !await _reports.HasCurrentAsync(project))
                throw new InvalidOperationException(QualityReports.StudyQualityReportRules.MissingForApproval);

            var now = DateTime.Now;
            // الخطوة تبقى 2 (QualityControl) حتى يوقّع رئيس الفرع
            project.QualityApprovedByUserId = viewer.Id;
            project.QualityApprovedAt = now;
            project.QualitySignatureId = await _signatures.GetCurrentIdAsync(viewer.Id);
            project.QualityBranchHeadApprovedAt = null;
            project.UpdatedAt = now;
            await _approval.StartAsync(project, viewer, now);   // يحفظها حفظ المشروع (السياق نفسه)
            await _service.UpdateAsync(project);

            await _kit.LogAsync(project.RequestId, StudyEntityType.Project, project.Id, StudyLogAction.Approved,
                $"اعتمد ضبط الجودة المشروع {project.Code} — بانتظار توقيع رئيس الفرع");
            await _approval.NotifyBranchHeadAsync(project);
            await _support.NotifyPlanManagersAsync(project, "اعتمد ضبط الجودة المشروع",
                $"اعتمد ضبط الجودة المشروع {project.Code} — {project.Name}: بانتظار توقيع رئيس الفرع، ثم رفع الجدول الزمني لتنفيذ المشروع");
            await _kit.NotifyProjectFollowersAsync(project, "اعتمد ضبط الجودة المشروع", "بانتظار توقيع رئيس الفرع");
            return await _support.DetailAsync(project.Id, viewer);
        }
    }
}
