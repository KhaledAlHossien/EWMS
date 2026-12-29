using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.TenderAwards.Queries.GetById
{
    public record GetSupervisionTenderAwardByIdQuery(int Id) : IRequest<SupervisionTenderAwardDto>;
}
