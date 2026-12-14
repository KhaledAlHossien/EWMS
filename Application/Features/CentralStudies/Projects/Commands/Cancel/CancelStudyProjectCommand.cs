using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Projects.Commands.Cancel
{
    public record CancelStudyProjectCommand(int Id, string Reason) : IRequest<StudyProjectDto>;
}
