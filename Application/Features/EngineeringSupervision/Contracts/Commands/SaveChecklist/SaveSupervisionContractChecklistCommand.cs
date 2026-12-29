using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contracts.Commands.SaveChecklist
{
    public record SaveSupervisionContractChecklistCommand(int Id, SupervisionContractChecklistDto Dto) : IRequest<SupervisionContractChecklistResultDto>;
}
