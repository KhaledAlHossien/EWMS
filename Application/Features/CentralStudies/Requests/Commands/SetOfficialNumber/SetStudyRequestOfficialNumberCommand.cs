using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Requests.Commands.SetOfficialNumber
{
    public record SetStudyRequestOfficialNumberCommand(int Id, StudyRequestOfficialNumberDto Dto) : IRequest<StudyRequestDto>;
}
