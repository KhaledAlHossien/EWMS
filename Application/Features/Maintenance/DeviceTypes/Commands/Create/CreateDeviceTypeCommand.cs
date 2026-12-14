using Application.DTOs.Request.Maintenance;
using Application.DTOs.Response.Maintenance;
using MediatR;

namespace Application.Features.Maintenance.DeviceTypes.Commands.Create
{
    public record CreateDeviceTypeCommand(DeviceTypeRequestDto Dto) : IRequest<DeviceTypeResponseDto>;
}
