using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contracts.Commands.Sign
{
    public record SignSupervisionContractCommand(int Id, SupervisionContractSignFormDto Dto) : IRequest<SupervisionContractDto>;
}
