using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Projects.Commands.ChangeStatus
{
    public record ChangeSupervisionProjectStatusCommand(int Id, SupervisionProjectStatusFormDto Dto) : IRequest<SupervisionProjectDto>;
}
