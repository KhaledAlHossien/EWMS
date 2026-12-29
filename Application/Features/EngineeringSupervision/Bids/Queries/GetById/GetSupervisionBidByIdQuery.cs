using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Bids.Queries.GetById
{
    public record GetSupervisionBidByIdQuery(int Id) : IRequest<SupervisionBidDto>;
}
