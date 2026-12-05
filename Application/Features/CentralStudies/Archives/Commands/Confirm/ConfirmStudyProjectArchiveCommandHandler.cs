using Application.DTOs.Response;
using Application.Features.CentralStudies.Projects;
using Application.Features.CentralStudies.Schedules;
using Application.Interfaces;
using Domain.Entities.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Archives.Commands.Confirm
{
    /// <summary>
    /// يؤكده مكتب الطباعة والأرشفة بعد تأكيد مخطط التنفيذ الزمني: يُحفظ من أكّده ومتى (الخطوة 5)، وتُنشأ سطور توقيع «تسليم المشروع»
    /// بحسب مساره ويُشعَر أول موقّع — حلّ محلّ «طلب اعتماد الإنجاز» (قرار المستخدم 2026-12-05). رفض التسليم يعيد المشروع إلى الأقسام.
    /// </summary>
    public class ConfirmStudyProjectArchiveCommandHandler : IRequestHandler<ConfirmStudyProjectArchiveCommand, StudyProjectArchiveDto>
    {
        private readonly IStudyProjectService _service;
        private readonly IStudyApprovalService _approvals;
        private readonly StudyKit _kit;
        private readonly StudyProjectSupport _projects;
        private readonly StudyArchiveSupport _support;

        public ConfirmStudyProjectArchiveCommandHandler(IStudyProjectService service, IStudyApprovalService approvals, StudyKit kit,
            StudyProjectSupport projects, StudyArchiveSupport support)
        {
            _service = service;
            _approvals = approvals;
            _kit = kit;
            _projects = projects;
            _support = support;
        }

        public async Task<StudyProjectArchiveDto> Handle(ConfirmStudyProjectArchiveCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            StudyRules.Require(viewer, StudyPermissions.ArchiveDrawings, "يؤكد الطباعة والأرشفة مكتب الطباعة والأرشفة");
            var project = await _projects.LoadAsync(request.ProjectId, viewer);
            StudyArchiveRules.EnsureConfirmAllowed(project);
            var rows = await _approvals.GetForOwnerAsync(StudyEntityType.Project, project.Id);
            if (StudyScheduleRules.IsHandoverPending(rows.Select(r => r.Decision)))
                throw new InvalidOperationException("تسليم المشروع قيد التوقيع مسبقاً");

            var now = DateTime.Now;
            project.QualityPhase = StudyQualityPhase.Archived;
            project.ArchivedByUserId = viewer.Id;
            project.ArchivedAt = now;
            project.UpdatedAt = now;
            // تسليم المشروع: المركزية إدارة المشاريع ثم رئيس الفرع؛ الجغرافي التنسيق والارتباط ثم إدارة المشاريع ثم رئيس الفرع
            await _kit.ResetApprovalsAsync(StudyEntityType.Project, project.Id, StudyRules.TrackOf(project.Request));
            await _service.UpdateAsync(project);

            await _kit.LogAsync(project.RequestId, StudyEntityType.Project, project.Id, StudyLogAction.Submitted,
                $"أكّد طباعة مخططات المشروع {project.Code} وأرشفتها، وأُرسل تسليم المشروع للتوقيع");
            await _kit.NotifyNextSignersAsync(ApprovalOwner.Of(project, project.RequestId));
            return await _support.DetailAsync(project, viewer);
        }
    }
}
