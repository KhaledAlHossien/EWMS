using Application.DTOs.Request.DeviceInventory;
using Application.DTOs.Response.DeviceInventory;
using MediatR;

namespace Application.Features.DeviceInventory.Sites.Commands.Create
{
    public record CreateSiteCommand(SiteRequestDto Dto) : IRequest<SiteResponseDto>;
}
