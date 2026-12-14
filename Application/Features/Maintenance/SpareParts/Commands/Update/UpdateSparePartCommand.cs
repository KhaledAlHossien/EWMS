using Application.DTOs.Request.Maintenance;
using Application.DTOs.Response.Maintenance;
using MediatR;

namespace Application.Features.Maintenance.SpareParts.Commands.Update
{
    public record UpdateSparePartCommand(int Id, SparePartRequestDto Dto) : IRequest<SparePartResponseDto>;
}
