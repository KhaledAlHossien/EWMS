using Application.DTOs.Response.Maintenance;
using MediatR;

namespace Application.Features.Maintenance.Requests.Queries.GetById
{
    public record GetMaintenanceRequestByIdQuery(int Id) : IRequest<MaintenanceRequestResponseDto>;
}
