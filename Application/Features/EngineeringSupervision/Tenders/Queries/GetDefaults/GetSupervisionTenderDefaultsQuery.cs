using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Queries.GetDefaults
{
    public record GetSupervisionTenderDefaultsQuery(int ProjectId, int Path) : IRequest<SupervisionTenderDefaultsDto>;
}
