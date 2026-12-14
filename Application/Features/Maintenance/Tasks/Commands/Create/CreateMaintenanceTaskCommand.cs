using Application.DTOs.Request.Maintenance;
using Application.DTOs.Response.Maintenance;
using MediatR;

namespace Application.Features.Maintenance.Tasks.Commands.Create
{
    public record CreateMaintenanceTaskCommand(SaveMaintenanceTaskDto Dto) : IRequest<MaintenanceTaskResponseDto>;
}
