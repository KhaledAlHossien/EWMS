using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Evaluations.Queries.GetById
{
    public record GetSupervisionEvaluationByIdQuery(int Id) : IRequest<SupervisionEvaluationDto>;
}
