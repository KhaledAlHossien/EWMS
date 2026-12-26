using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contracts.Queries.GetById
{
    public record GetSupervisionContractByIdQuery(int Id) : IRequest<SupervisionContractDto>;
}
