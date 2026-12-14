using Application.DTOs.Request.DeviceInventory;
using Application.DTOs.Response.DeviceInventory;
using MediatR;

namespace Application.Features.DeviceInventory.Devices.Commands.Update
{
    public record UpdateDeviceCommand(int Id, DeviceRequestDto Dto) : IRequest<DeviceResponseDto>;
}
