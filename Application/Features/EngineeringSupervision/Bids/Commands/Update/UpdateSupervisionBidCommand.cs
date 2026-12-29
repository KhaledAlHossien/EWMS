using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Bids.Commands.Update
{
    public record UpdateSupervisionBidCommand(int Id, SupervisionBidFormDto Dto) : IRequest<SupervisionBidDto>;
}
