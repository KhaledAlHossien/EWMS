using Application.DTOs.Response.DeviceInventory;
using MediatR;

namespace Application.Features.DeviceInventory.Sites.Queries.GetAll
{
    public record GetAllSitesQuery : IRequest<List<SiteResponseDto>>;
}
