using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Bids.Commands.EnterPrice
{
    public record EnterSupervisionBidPriceCommand(int Id, SupervisionBidPriceFormDto Dto) : IRequest<SupervisionBidDto>;
}
