using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Lookups.Catalogs.Commands.Create
{
    public record CreateStudyLookupCommand(StudyLookupKind Kind, StudyLookupFormDto Dto) : IRequest<StudyLookupDto>;
}
