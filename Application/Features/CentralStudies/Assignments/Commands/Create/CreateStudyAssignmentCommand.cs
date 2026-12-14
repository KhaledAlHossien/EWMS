using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Assignments.Commands.Create
{
    public record CreateStudyAssignmentCommand(StudyAssignmentFormDto Dto) : IRequest<StudyAssignmentDto>;
}
