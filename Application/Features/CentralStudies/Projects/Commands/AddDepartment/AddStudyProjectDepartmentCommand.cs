using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Projects.Commands.AddDepartment
{
    public record AddStudyProjectDepartmentCommand(int ProjectId, int DepartmentId) : IRequest<StudyProjectDto>;
}
