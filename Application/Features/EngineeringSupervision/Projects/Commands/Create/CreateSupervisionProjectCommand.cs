using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Projects.Commands.Create
{
    public record CreateSupervisionProjectCommand(SupervisionProjectFormDto Dto) : IRequest<SupervisionProjectDto>;
}
