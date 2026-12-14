using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.DesignApprovals.Commands.Update
{
    public record UpdateDesignApprovalCommand(int Id, DesignApprovalFormDto Dto) : IRequest<DesignApprovalDto>;
}
