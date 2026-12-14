using Application.DTOs.Response.MapLayers;
using MediatR;

namespace Application.Features.Map.Queries.GetBranches
{
    public record GetMapBranchesQuery : IRequest<List<MapBranchOptionDto>>;
}
