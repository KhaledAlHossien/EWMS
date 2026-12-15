using Application.DTOs.Response.CentralStudies;
using Application.Features.CentralStudies.Approvals;
using Application.Features.CentralStudies.Projects;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Schedules.Commands.Approve
{
    /// <summary>
    /// يوقّع المستخدم سطره الحالي في تواقيع الجدول الزمني لتنفيذ المشروع بالموافقة (قرار المستخدم 2026-12-10: المركزية = إدارة التصميم ثم
    /// إدارة المشاريع ثم رئيس الفرع، والفرع الجغرافي = ضبط الجودة ثم التنسيق والارتباط ثم إدارة المشاريع ثم رئيس الفرع).
    /// القرار نفسه عبر StudyApprovalDecider (كـ StudyApprovals/Decide): الترتيب، والصلاحية بالصفة، ونسخة التوقيع، ثم إشعار التالي،
    /// واكتمال التواقيع = الموافقة وإشعار مكتب الطباعة والأرشفة.
    /// </summary>
    public class ApproveStudyScheduleCommandHandler : IRequestHandler<ApproveStudyScheduleCommand, StudyProjectDto>
    {
        private readonly StudyApprovalDecider _decider;
        private readonly StudyKit _kit;
        private readonly StudyProjectSupport _projects;
        private readonly StudyScheduleSupport _support;

        public ApproveStudyScheduleCommandHandler(StudyApprovalDecider decider, StudyKit kit, StudyProjectSupport projects, StudyScheduleSupport support)
        {
            _decider = decider;
            _kit = kit;
            _projects = projects;
            _support = support;
        }

        public async Task<StudyProjectDto> Handle(ApproveStudyScheduleCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var rowId = await _support.RowToDecideAsync(request.ProjectId, viewer);
            await _decider.DecideAsync(rowId, StudyDecision.Approved, null);
            return await _projects.DetailAsync(request.ProjectId, viewer);
        }
    }
}
