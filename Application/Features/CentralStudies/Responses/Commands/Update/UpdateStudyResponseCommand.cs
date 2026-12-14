using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Responses.Commands.Update
{
    public record UpdateStudyResponseCommand(int Id, StudyResponseFormDto Dto) : IRequest<StudyResponseDto>;
}
