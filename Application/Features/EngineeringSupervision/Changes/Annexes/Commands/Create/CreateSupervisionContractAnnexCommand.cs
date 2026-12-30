using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Changes.Annexes.Commands.Create
{
    public record CreateSupervisionContractAnnexCommand(SupervisionContractAnnexFormDto Dto) : IRequest<SupervisionContractAnnexDto>;
}
