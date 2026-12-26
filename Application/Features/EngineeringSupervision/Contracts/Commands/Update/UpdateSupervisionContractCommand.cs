using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contracts.Commands.Update
{
    public record UpdateSupervisionContractCommand(int Id, SupervisionContractFormDto Dto) : IRequest<SupervisionContractDto>;
}
