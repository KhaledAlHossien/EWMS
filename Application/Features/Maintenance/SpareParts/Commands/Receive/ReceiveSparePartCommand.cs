using Application.DTOs.Request.Maintenance;
using Application.DTOs.Response.Maintenance;
using MediatR;

namespace Application.Features.Maintenance.SpareParts.Commands.Receive
{
    public record ReceiveSparePartCommand(int Id, ReceiveSparePartDto Dto) : IRequest<SparePartResponseDto>;
}
