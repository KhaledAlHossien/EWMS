using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Projects.Queries.GetById
{
    public record GetSupervisionProjectByIdQuery(int Id) : IRequest<SupervisionProjectDto>;
}
