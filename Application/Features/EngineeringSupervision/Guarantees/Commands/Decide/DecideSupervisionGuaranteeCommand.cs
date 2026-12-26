using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Guarantees.Commands.Decide
{
    public record DecideSupervisionGuaranteeCommand(int Id, SupervisionGuaranteeDecisionFormDto Dto) : IRequest<SupervisionGuaranteeDto>;
}
