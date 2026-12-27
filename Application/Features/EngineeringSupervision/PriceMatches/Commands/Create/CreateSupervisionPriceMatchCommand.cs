using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.PriceMatches.Commands.Create
{
    public record CreateSupervisionPriceMatchCommand(SupervisionPriceMatchFormDto Dto) : IRequest<SupervisionPriceMatchDto>;
}
