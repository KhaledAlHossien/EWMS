using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Changes.Annexes.Queries.GetById
{
    public record GetSupervisionContractAnnexByIdQuery(int Id) : IRequest<SupervisionContractAnnexDto>;
}
