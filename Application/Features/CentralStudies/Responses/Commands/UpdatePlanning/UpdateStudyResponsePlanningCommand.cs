using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Responses.Commands.UpdatePlanning
{
    public record UpdateStudyResponsePlanningCommand(int Id, StudyResponsePlanningFormDto Dto) : IRequest<StudyResponseDto>;
}
