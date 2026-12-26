using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.ExecutingBranches.Commands.Create
{
    public record CreateSupervisionExecutingBranchCommand(SupervisionExecutingBranchFormDto Dto) : IRequest<SupervisionExecutingBranchDto>;
}
