using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contracts.Commands.Cancel
{
    public record CancelSupervisionContractCommand(int Id, SupervisionReasonDto Dto) : IRequest<SupervisionContractDto>;
}
