using Application.DTOs.Request.Maintenance;
using Application.DTOs.Response.Maintenance;
using MediatR;

namespace Application.Features.Maintenance.MaintenanceDevices.Commands.Create
{
    public record CreateDeviceMaintenanceCommand(DeviceMaintenanceRequestDto Dto) : IRequest<DeviceMaintenanceResponseDto>;
}
