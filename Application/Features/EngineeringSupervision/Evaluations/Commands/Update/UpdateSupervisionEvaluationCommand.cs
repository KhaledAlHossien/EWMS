using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Evaluations.Commands.Update
{
    public record UpdateSupervisionEvaluationCommand(int Id, SupervisionEvaluationFormDto Dto) : IRequest<SupervisionEvaluationDto>;
}
