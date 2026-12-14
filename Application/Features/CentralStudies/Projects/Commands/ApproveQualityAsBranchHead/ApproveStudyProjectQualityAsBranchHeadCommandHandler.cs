using Application.DTOs.Response.CentralStudies;
using Application.Features.CentralStudies.Approvals;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Projects.Commands.ApproveQualityAsBranchHead
{
    /// <summary>
    /// يوقّع رئيس الفرع (SignStudyAsBranchHead، فرع المشروع، ولم يوقّع سطر الجودة) سطره في «اعتماد ضبط الجودة» بالموافقة.
    /// القرار عبر StudyApprovalDecider (كـ StudyApprovals/Decide): نسخة التوقيع، والانتقال إلى الخطوة 3، وإشعار من بعده.
    /// </summary>
    public class ApproveStudyProjectQualityAsBranchHeadCommandHandler : IRequestHandler<ApproveStudyProjectQualityAsBranchHeadCommand, StudyProjectDto>
    {
        private readonly StudyApprovalDecider _decider;
        private readonly StudyKit _kit;
        private readonly StudyProjectSupport _projects;
        private readonly StudyQualityApprovalSupport _support;

        public ApproveStudyProjectQualityAsBranchHeadCommandHandler(StudyApprovalDecider decider, StudyKit kit, StudyProjectSupport projects,
            StudyQualityApprovalSupport support)
        {
            _decider = decider;
            _kit = kit;
            _projects = projects;
            _support = support;
        }

        public async Task<StudyProjectDto> Handle(ApproveStudyProjectQualityAsBranchHeadCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var rowId = await _support.RowToDecideAsync(request.Id, viewer);
            await _decider.DecideAsync(rowId, StudyDecision.Approved, null);
            return await _projects.DetailAsync(request.Id, viewer);
        }
    }
}
