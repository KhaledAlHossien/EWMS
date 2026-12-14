using Application.DTOs.Response.Maintenance;
using MediatR;

namespace Application.Features.Maintenance.RequestStatuses.Queries.GetAll
{
    public record GetAllMaintenanceRequestStatusesQuery : IRequest<List<MaintenanceRequestStatusResponseDto>>;
}
