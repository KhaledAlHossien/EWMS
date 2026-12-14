using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Projects.Commands.AddMember
{
    public record AddStudyProjectMemberCommand(int ProjectDepartmentId, ProjectMemberFormDto Dto) : IRequest<StudyProjectDto>;
}
