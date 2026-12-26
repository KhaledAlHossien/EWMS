using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Guarantees.Commands.Create
{
    public record CreateSupervisionGuaranteeCommand(SupervisionGuaranteeFormDto Dto) : IRequest<SupervisionGuaranteeDto>;
}
