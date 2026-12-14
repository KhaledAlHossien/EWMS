using Application.DTOs.Response.CentralStudies;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Approvals.Commands.Decide
{
    public class DecideStudyApprovalCommandHandler : IRequestHandler<DecideStudyApprovalCommand, StudyApprovalDto>
    {
        private readonly StudyApprovalDecider _decider;
        private readonly StudyKit _kit;

        public DecideStudyApprovalCommandHandler(StudyApprovalDecider decider, StudyKit kit)
        {
            _decider = decider;
            _kit = kit;
        }

        public async Task<StudyApprovalDto> Handle(DecideStudyApprovalCommand request, CancellationToken ct)
        {
            var updated = await _decider.DecideAsync(request.Id, (StudyDecision)request.Dto.Decision, request.Dto.Note);
            return _kit.Mapper.Map<StudyApprovalDto>(updated);
        }
    }
}
