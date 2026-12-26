using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Boqs.Queries.GetByProject
{
    public record GetSupervisionBoqsQuery(int ProjectId) : IRequest<List<SupervisionBoqDto>>;
}
