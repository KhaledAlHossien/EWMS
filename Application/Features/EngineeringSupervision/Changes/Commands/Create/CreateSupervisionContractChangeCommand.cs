using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Changes.Commands.Create
{
    public record CreateSupervisionContractChangeCommand(SupervisionContractChangeFormDto Dto) : IRequest<SupervisionContractChangeDto>;
}
