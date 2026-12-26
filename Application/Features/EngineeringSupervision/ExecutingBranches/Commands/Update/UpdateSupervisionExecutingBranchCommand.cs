using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.ExecutingBranches.Commands.Update
{
    public record UpdateSupervisionExecutingBranchCommand(int Id, SupervisionExecutingBranchFormDto Dto) : IRequest<SupervisionExecutingBranchDto>;
}
