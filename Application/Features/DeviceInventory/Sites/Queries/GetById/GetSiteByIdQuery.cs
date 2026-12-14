using Application.DTOs.Response.DeviceInventory;
using MediatR;

namespace Application.Features.DeviceInventory.Sites.Queries.GetById
{
    public record GetSiteByIdQuery(int Id) : IRequest<SiteResponseDto>;
}
