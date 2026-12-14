using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.ArchitecturalVersions.Commands.Create
{
    public record CreateArchitecturalVersionCommand(int DrawingId, ArchitecturalVersionFormDto Dto) : IRequest<StudyDrawingDto>;
}
