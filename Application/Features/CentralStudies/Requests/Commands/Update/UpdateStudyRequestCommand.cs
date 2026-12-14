using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Requests.Commands.Update
{
    public record UpdateStudyRequestCommand(int Id, StudyRequestFormDto Dto) : IRequest<StudyRequestDto>;
}
