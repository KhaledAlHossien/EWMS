using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Guarantees.Commands.Update
{
    public record UpdateSupervisionGuaranteeCommand(int Id, SupervisionGuaranteeFormDto Dto) : IRequest<SupervisionGuaranteeDto>;
}
