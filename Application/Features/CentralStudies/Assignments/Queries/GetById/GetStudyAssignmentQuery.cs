using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Assignments.Queries.GetById
{
    public record GetStudyAssignmentQuery(int Id) : IRequest<StudyAssignmentDto>;
}
