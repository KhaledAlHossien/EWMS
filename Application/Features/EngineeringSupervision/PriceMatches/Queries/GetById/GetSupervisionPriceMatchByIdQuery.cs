using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.PriceMatches.Queries.GetById
{
    public record GetSupervisionPriceMatchByIdQuery(int Id, bool AllItems) : IRequest<SupervisionPriceMatchDto>;
}
