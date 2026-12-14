using Application.DTOs.Request.Maintenance;
using Application.DTOs.Response.Maintenance;
using MediatR;

namespace Application.Features.Maintenance.RequestStatuses.Commands.Update
{
    public record UpdateMaintenanceRequestStatusCommand(int Id, MaintenanceRequestStatusRequestDto Dto) : IRequest<MaintenanceRequestStatusResponseDto>;
}
