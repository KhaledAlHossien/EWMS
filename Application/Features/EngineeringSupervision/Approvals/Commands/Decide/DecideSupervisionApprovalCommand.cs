using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Approvals.Commands.Decide
{
    public record DecideSupervisionApprovalCommand(int Id, SupervisionDecisionDto Dto) : IRequest<SupervisionDocumentDto>;
}
