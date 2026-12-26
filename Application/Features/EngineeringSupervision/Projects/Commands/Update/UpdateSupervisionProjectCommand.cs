using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Projects.Commands.Update
{
    public record UpdateSupervisionProjectCommand(int Id, SupervisionProjectFormDto Dto) : IRequest<SupervisionProjectDto>;
}
