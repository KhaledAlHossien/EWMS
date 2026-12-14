using Application.DTOs.Response.CentralStudies;
using Application.Features.CentralStudies.Approvals;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Projects.Commands.ReturnQualityAsBranchHead
{
    /// <summary>
    /// يرفض رئيس الفرع سطره في «اعتماد ضبط الجودة» بسبب: يبقى المشروع في الخطوة 2 ويُمسح اعتماد الجودة، فيستطيع قسم الجودة
    /// إعادة فتح مراحله أو إعادة المشروع إلى الأقسام أو الاعتماد من جديد (فيعود إلى رئيس الفرع). القرار عبر StudyApprovalDecider.
    /// </summary>
    public class ReturnStudyProjectQualityAsBranchHeadCommandHandler : IRequestHandler<ReturnStudyProjectQualityAsBranchHeadCommand, StudyProjectDto>
    {
        private readonly StudyApprovalDecider _decider;
        private readonly StudyKit _kit;
        private readonly StudyProjectSupport _projects;
        private readonly StudyQualityApprovalSupport _support;

        public ReturnStudyProjectQualityAsBranchHeadCommandHandler(StudyApprovalDecider decider, StudyKit kit, StudyProjectSupport projects,
            StudyQualityApprovalSupport support)
        {
            _decider = decider;
            _kit = kit;
            _projects = projects;
            _support = support;
        }

        public async Task<StudyProjectDto> Handle(ReturnStudyProjectQualityAsBranchHeadCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var rowId = await _support.RowToDecideAsync(request.Id, viewer);
            await _decider.DecideAsync(rowId, StudyDecision.Rejected, request.Reason.Trim());
            return await _projects.DetailAsync(request.Id, viewer);
        }
    }
}
