using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contracts.Commands.ReturnToPreparation
{
    public record ReturnSupervisionContractCommand(int Id, SupervisionReasonDto Dto) : IRequest<SupervisionContractDto>;
}
