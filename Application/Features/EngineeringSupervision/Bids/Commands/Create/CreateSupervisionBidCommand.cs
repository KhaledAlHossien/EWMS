using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Bids.Commands.Create
{
    public record CreateSupervisionBidCommand(SupervisionBidFormDto Dto) : IRequest<SupervisionBidDto>;
}
