using Application.DTOs.Request.DeviceInventory;
using Application.DTOs.Response.DeviceInventory;
using MediatR;

namespace Application.Features.DeviceInventory.Devices.Commands.Create
{
    public record CreateDeviceCommand(DeviceRequestDto Dto) : IRequest<DeviceResponseDto>;
}
