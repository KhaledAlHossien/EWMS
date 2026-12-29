using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Queries.GetById
{
    public record GetSupervisionTenderByIdQuery(int Id) : IRequest<SupervisionTenderDto>;
}
