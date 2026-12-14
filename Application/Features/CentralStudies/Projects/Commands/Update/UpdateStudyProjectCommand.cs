using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Projects.Commands.Update
{
    public record UpdateStudyProjectCommand(int Id, StudyProjectFormDto Dto) : IRequest<StudyProjectDto>;
}
