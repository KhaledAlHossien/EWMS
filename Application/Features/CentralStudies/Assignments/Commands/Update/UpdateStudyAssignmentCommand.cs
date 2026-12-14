using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Assignments.Commands.Update
{
    public record UpdateStudyAssignmentCommand(int Id, StudyAssignmentFormDto Dto) : IRequest<StudyAssignmentDto>;
}
