using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Boqs.Queries.GetById
{
    public record GetSupervisionBoqByIdQuery(int Id) : IRequest<SupervisionBoqDto>;
}
