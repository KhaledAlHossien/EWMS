using Application.DTOs.Request.Maintenance;
using Application.DTOs.Response.Maintenance;
using MediatR;

namespace Application.Features.Maintenance.RequestStatuses.Commands.Create
{
    public record CreateMaintenanceRequestStatusCommand(MaintenanceRequestStatusRequestDto Dto) : IRequest<MaintenanceRequestStatusResponseDto>;
}
