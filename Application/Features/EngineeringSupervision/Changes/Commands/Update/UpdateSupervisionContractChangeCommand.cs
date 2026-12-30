using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Changes.Commands.Update
{
    public record UpdateSupervisionContractChangeCommand(int Id, SupervisionContractChangeFormDto Dto) : IRequest<SupervisionContractChangeDto>;
}
