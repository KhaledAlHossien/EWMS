using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Requests.Commands.Create
{
    public record CreateStudyRequestCommand(StudyRequestFormDto Dto) : IRequest<StudyRequestDto>;
}
