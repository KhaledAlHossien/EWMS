using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.CreateContract
{
    public record CreateSupervisionTenderContractCommand(int Id, SupervisionTenderContractFormDto Dto) : IRequest<SupervisionContractDto>;
}
