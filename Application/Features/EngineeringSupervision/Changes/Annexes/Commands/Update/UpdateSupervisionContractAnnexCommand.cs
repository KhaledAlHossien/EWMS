using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Changes.Annexes.Commands.Update
{
    public record UpdateSupervisionContractAnnexCommand(int Id, SupervisionContractAnnexFormDto Dto) : IRequest<SupervisionContractAnnexDto>;
}
