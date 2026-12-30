using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Changes.Queries.GetFormData
{
    public record GetSupervisionChangeFormDataQuery(int ContractId) : IRequest<SupervisionChangeFormDataDto>;
}
