using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Responses.Commands.Create
{
    public record CreateStudyResponseCommand(StudyResponseFormDto Dto) : IRequest<StudyResponseDto>;
}
