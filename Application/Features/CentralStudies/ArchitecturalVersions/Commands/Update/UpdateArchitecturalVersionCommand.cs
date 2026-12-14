using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.ArchitecturalVersions.Commands.Update
{
    public record UpdateArchitecturalVersionCommand(int Id, ArchitecturalVersionFormDto Dto) : IRequest<StudyDrawingDto>;
}
