using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Indicators.Queries.Get
{
    public record GetSupervisionIndicatorsQuery(SupervisionIndicatorFilterDto Filter) : IRequest<SupervisionIndicatorsDto>;
}
