using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contracts.Commands.Terminate
{
    public record TerminateSupervisionContractCommand(int Id, SupervisionReasonDto Dto) : IRequest<SupervisionContractDto>;
}
