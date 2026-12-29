using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.TenderSessions.Queries.GetById
{
    public record GetSupervisionTenderSessionByIdQuery(int Id) : IRequest<SupervisionTenderSessionDto>;
}
