using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Changes.Queries.GetById
{
    public record GetSupervisionContractChangeByIdQuery(int Id) : IRequest<SupervisionContractChangeDto>;
}
