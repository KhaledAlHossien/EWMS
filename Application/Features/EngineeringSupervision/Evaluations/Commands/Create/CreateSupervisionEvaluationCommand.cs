using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Evaluations.Commands.Create
{
    public record CreateSupervisionEvaluationCommand(SupervisionEvaluationFormDto Dto) : IRequest<SupervisionEvaluationDto>;
}
