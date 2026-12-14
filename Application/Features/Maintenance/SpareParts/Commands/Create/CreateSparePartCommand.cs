using Application.DTOs.Request.Maintenance;
using Application.DTOs.Response.Maintenance;
using MediatR;

namespace Application.Features.Maintenance.SpareParts.Commands.Create
{
    public record CreateSparePartCommand(SparePartRequestDto Dto) : IRequest<SparePartResponseDto>;
}
