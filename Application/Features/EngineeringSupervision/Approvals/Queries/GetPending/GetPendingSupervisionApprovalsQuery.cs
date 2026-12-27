using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Approvals.Queries.GetPending
{
    public record GetPendingSupervisionApprovalsQuery(int Page, int PageSize) : IRequest<PagedResultDto<SupervisionPendingApprovalDto>>;
}
