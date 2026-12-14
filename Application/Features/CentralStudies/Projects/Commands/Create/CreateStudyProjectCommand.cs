using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Projects.Commands.Create
{
    public record CreateStudyProjectCommand(StudyProjectFormDto Dto) : IRequest<StudyProjectDto>;
}
