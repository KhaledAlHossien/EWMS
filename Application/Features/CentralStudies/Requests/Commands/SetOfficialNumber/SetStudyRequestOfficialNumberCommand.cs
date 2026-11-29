using Application.DTOs.Request;
using Application.DTOs.Response;
using MediatR;

namespace Application.Features.CentralStudies.Requests.Commands.SetOfficialNumber
{
    public record SetStudyRequestOfficialNumberCommand(int Id, StudyRequestOfficialNumberDto Dto) : IRequest<StudyRequestDto>;
}
