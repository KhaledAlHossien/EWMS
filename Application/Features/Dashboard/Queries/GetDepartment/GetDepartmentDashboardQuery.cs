using Application.DTOs.Response.Dashboard;
using MediatR;

namespace Application.Features.Dashboard.Queries.GetDepartment
{
    public record GetDepartmentDashboardQuery(int? DepartmentId) : IRequest<DepartmentDashboardDto>;
}
