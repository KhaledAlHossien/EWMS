using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Evaluations.Queries.GetAll
{
    public record GetSupervisionEvaluationsQuery(SupervisionDocumentFilterDto Filter) : IRequest<PagedResultDto<SupervisionEvaluationDto>>;
}
