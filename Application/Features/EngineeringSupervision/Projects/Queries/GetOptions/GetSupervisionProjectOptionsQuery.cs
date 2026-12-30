using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Projects.Queries.GetOptions
{
    public record GetSupervisionProjectOptionsQuery(string? Search, int? BranchId) : IRequest<List<SupervisionProjectOptionDto>>;
}
