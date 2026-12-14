using Application.DTOs.Request.DeviceInventory;
using Application.DTOs.Response.DeviceInventory;
using MediatR;

namespace Application.Features.DeviceInventory.Sites.Commands.Update
{
    public record UpdateSiteCommand(int Id, SiteRequestDto Dto) : IRequest<SiteResponseDto>;
}
