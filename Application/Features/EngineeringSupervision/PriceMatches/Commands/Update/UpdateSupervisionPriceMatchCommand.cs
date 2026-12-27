using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.PriceMatches.Commands.Update
{
    public record UpdateSupervisionPriceMatchCommand(int Id, SupervisionPriceMatchFormDto Dto) : IRequest<SupervisionPriceMatchDto>;
}
