using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Dashboards.Queries.GetContracting
{
    /// <param name="Days">مدى المواعيد القادمة بالأيام؛ فارغ = 30</param>
    public record GetSupervisionContractingDashboardQuery(int? BranchId = null, int? Days = null) : IRequest<SupervisionContractingDashboardDto>;
}
