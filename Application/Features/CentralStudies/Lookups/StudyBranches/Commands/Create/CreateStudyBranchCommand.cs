using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Lookups.StudyBranches.Commands.Create
{
    public record CreateStudyBranchCommand(StudyBranchFormDto Dto) : IRequest<StudyBranchDto>;
}
