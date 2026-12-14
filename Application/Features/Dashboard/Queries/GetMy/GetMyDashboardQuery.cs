using Application.DTOs.Response.Dashboard;
using MediatR;

namespace Application.Features.Dashboard.Queries.GetMy
{
    public record GetMyDashboardQuery : IRequest<EmployeeDashboardDto>;
}
