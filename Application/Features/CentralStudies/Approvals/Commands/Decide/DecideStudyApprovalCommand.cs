using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Approvals.Commands.Decide
{
    public record DecideStudyApprovalCommand(int Id, StudyDecisionDto Dto) : IRequest<StudyApprovalDto>;
}
