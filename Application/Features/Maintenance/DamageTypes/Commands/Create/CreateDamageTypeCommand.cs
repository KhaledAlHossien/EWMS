using Application.DTOs.Request.Maintenance;
using Application.DTOs.Response.Maintenance;
using MediatR;

namespace Application.Features.Maintenance.DamageTypes.Commands.Create
{
    public record CreateDamageTypeCommand(DamageTypeRequestDto Dto) : IRequest<DamageTypeResponseDto>;
}
