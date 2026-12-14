using Application.DTOs.Request.DeviceInventory;
using Application.DTOs.Response.DeviceInventory;
using MediatR;

namespace Application.Features.DeviceInventory.Installations.Commands.Update
{
    public record UpdateInstallationCommand(int Id, InstallationRequestDto Dto) : IRequest<DeviceSiteResponseDto>;
}
