using Application.DTOs.Response;
using Application.Interfaces;
using Domain.Entities.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Projects.Commands.ApproveQuality
{
    /// <summary>
    /// يعتمدها من يملك SignStudyAsQualityControl وهو من قسم ضبط الجودة، بعد إغلاق كل مراحل الجودة (مرحلة واحدة على الأقل — عمل الجودة إلزامي).
    /// يُحفظ معها نسخة توقيعه الحالية لحظتها (كتواقيع المستندات)، ثم ينتقل المشروع إلى خطوة مخطط التنفيذ الزمني
    /// (التخطيط وإدارة المشاريع يرفعه ويؤكده، وإدارة التصميم توافق عليه)، ثم الطباعة والأرشفة ثم تسليم المشروع للتوقيع.
    /// يُعلَم بالاعتماد: رافعو المخطط، ومديرو خطة العمل ومدير المشروع، وإدارة التصميم.
    /// </summary>
    public class ApproveStudyProjectQualityCommandHandler : IRequestHandler<ApproveStudyProjectQualityCommand, StudyProjectDto>
    {
        private readonly IStudyProjectService _service;
        private readonly IUserSignatureService _signatures;
        private readonly StudyKit _kit;
        private readonly StudyProjectSupport _support;
        private readonly Schedules.StudyScheduleSupport _schedule;
        private readonly QualityReports.StudyQualityReportSupport _reports;

        public ApproveStudyProjectQualityCommandHandler(IStudyProjectService service, IUserSignatureService signatures, StudyKit kit,
            StudyProjectSupport support, Schedules.StudyScheduleSupport schedule, QualityReports.StudyQualityReportSupport reports)
        {
            _reports = reports;
            _service = service;
            _signatures = signatures;
            _kit = kit;
            _support = support;
            _schedule = schedule;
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
            project.QualityPhase = StudyQualityPhase.QualityApproved;
            project.QualityApprovedByUserId = viewer.Id;
            project.QualityApprovedAt = now;
            project.QualitySignatureId = await _signatures.GetCurrentIdAsync(viewer.Id);
            project.UpdatedAt = now;
            await _service.UpdateAsync(project);

            await _kit.LogAsync(project.RequestId, StudyEntityType.Project, project.Id, StudyLogAction.Approved,
                $"اعتمد ضبط الجودة المشروع {project.Code}");
            await _schedule.NotifyUploadersAsync(project, "مشروع بانتظار مخطط التنفيذ الزمني",
                $"اعتمد ضبط الجودة المشروع {project.Code} — {project.Name}: ارفع مخطط التنفيذ الزمني (ملف PDF، وXML اختياري) ثم أكّده");
            await _support.NotifyPlanManagersAsync(project, "اعتمد ضبط الجودة المشروع",
                $"اعتمد ضبط الجودة المشروع {project.Code} — {project.Name}: الخطوة التالية رفع مخطط التنفيذ الزمني من التخطيط وإدارة المشاريع، ثم تواقيع اعتماده، ثم الطباعة والأرشفة وتسليم المشروع");
            // إدارة التصميم تُعلَم كإدارة المشاريع (2026-12-10، طلب المستخدم): حاملو SignStudyAsDesignManagement في فرع المشروع
            await _kit.NotifyHoldersAsync(StudyPermissions.SignAsDesignManagement, project.BranchId, null,
                "اعتمد ضبط الجودة المشروع",
                $"اعتمد ضبط الجودة المشروع {project.Code} — {project.Name}: الخطوة التالية رفع مخطط التنفيذ الزمني من التخطيط وإدارة المشاريع، ثم تواقيع اعتماده، ثم الطباعة والأرشفة وتسليم المشروع",
                StudyEntityType.Project, project.Id);
            return await _support.DetailAsync(project.Id, viewer);
        }
    }
}
