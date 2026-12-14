using Application.DTOs.Request.Maintenance;
using Application.DTOs.Response.Maintenance;
using MediatR;

namespace Application.Features.Maintenance.MaintenanceDevices.Commands.Update
{
    public record UpdateDeviceMaintenanceCommand(int Id, DeviceMaintenanceRequestDto Dto) : IRequest<DeviceMaintenanceResponseDto>;
}
