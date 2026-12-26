using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contracts.Commands.Create
{
    public record CreateSupervisionContractCommand(SupervisionContractFormDto Dto) : IRequest<SupervisionContractDto>;
}
