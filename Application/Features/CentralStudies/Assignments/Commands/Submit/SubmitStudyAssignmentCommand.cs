using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Assignments.Commands.Submit
{
    public record SubmitStudyAssignmentCommand(int Id) : IRequest<StudyAssignmentDto>;
}
