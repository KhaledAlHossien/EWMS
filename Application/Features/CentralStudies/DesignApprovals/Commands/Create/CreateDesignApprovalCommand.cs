using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.DesignApprovals.Commands.Create
{
    public record CreateDesignApprovalCommand(DesignApprovalFormDto Dto) : IRequest<DesignApprovalDto>;
}
