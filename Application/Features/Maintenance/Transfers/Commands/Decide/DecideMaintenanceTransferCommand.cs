using Application.DTOs.Request.Maintenance;
using Application.DTOs.Response.Maintenance;
using MediatR;

namespace Application.Features.Maintenance.Transfers.Commands.Decide
{
    public record DecideMaintenanceTransferCommand(int TransferId, DecideMaintenanceTransferDto Dto) : IRequest<MaintenanceTransferDto>;
}
