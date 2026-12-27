using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Visits.Queries.GetById
{
    public record GetSupervisionVisitByIdQuery(int Id) : IRequest<SupervisionVisitDto>;
}
