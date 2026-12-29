using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contracts.Queries.GetChecklist
{
    public record GetSupervisionContractChecklistQuery(int Id) : IRequest<SupervisionContractChecklistResultDto>;
}
