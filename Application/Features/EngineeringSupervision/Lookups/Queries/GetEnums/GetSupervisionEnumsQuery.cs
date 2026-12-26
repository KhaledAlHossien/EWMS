using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Lookups.Queries.GetEnums
{
    public record GetSupervisionEnumsQuery : IRequest<Dictionary<string, List<SupervisionEnumValueDto>>>;
}
