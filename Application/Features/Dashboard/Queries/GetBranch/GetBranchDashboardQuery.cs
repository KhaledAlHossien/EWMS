using Application.DTOs.Response.Dashboard;
using MediatR;

namespace Application.Features.Dashboard.Queries.GetBranch
{
    public record GetBranchDashboardQuery(int? BranchId) : IRequest<BranchDashboardDto>;
}
