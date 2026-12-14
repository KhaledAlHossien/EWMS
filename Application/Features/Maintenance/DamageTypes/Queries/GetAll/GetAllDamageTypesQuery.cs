using Application.DTOs.Response.Maintenance;
using MediatR;

namespace Application.Features.Maintenance.DamageTypes.Queries.GetAll
{
    public record GetAllDamageTypesQuery : IRequest<List<DamageTypeResponseDto>>;
}
