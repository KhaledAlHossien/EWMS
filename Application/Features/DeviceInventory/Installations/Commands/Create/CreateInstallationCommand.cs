using Application.DTOs.Request.DeviceInventory;
using Application.DTOs.Response.DeviceInventory;
using MediatR;

namespace Application.Features.DeviceInventory.Installations.Commands.Create
{
    public record CreateInstallationCommand(InstallationRequestDto Dto) : IRequest<DeviceSiteResponseDto>;
}
