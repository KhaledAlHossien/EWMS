using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Acceptances.Queries.GetById
{
    public record GetSupervisionAcceptanceByIdQuery(int Id) : IRequest<SupervisionAcceptanceDto>;
}
