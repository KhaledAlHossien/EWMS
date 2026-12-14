using Application.DTOs.Request.Maintenance;
using Application.DTOs.Response.Maintenance;
using MediatR;

namespace Application.Features.Maintenance.DeviceTypes.Commands.Update
{
    public record UpdateDeviceTypeCommand(int Id, DeviceTypeRequestDto Dto) : IRequest<DeviceTypeResponseDto>;
}
