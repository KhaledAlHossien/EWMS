using MediatR;

namespace Application.Features.EngineeringSupervision.Dashboards.Queries.GetRequestingParties
{
    public record GetSupervisionRequestingPartiesQuery(int? BranchId = null) : IRequest<List<string>>;
}
