using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Lookups.Catalogs.Commands.Update
{
    public record UpdateStudyLookupCommand(StudyLookupKind Kind, int Id, StudyLookupFormDto Dto) : IRequest<StudyLookupDto>;
}
