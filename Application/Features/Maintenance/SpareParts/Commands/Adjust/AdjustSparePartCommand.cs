using Application.DTOs.Request.Maintenance;
using Application.DTOs.Response.Maintenance;
using MediatR;

namespace Application.Features.Maintenance.SpareParts.Commands.Adjust
{
    public record AdjustSparePartCommand(int Id, AdjustSparePartDto Dto) : IRequest<SparePartResponseDto>;
}
