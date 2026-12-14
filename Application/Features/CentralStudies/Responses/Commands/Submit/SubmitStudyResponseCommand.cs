using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Responses.Commands.Submit
{
    public record SubmitStudyResponseCommand(int Id) : IRequest<StudyResponseDto>;
}
