using Application.DTOs.Request.Maintenance;
using Application.DTOs.Response.Maintenance;
using MediatR;

namespace Application.Features.Maintenance.DamageTypes.Commands.Update
{
    public record UpdateDamageTypeCommand(int Id, DamageTypeRequestDto Dto) : IRequest<DamageTypeResponseDto>;
}
