using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Drawings.Commands.Update
{
    public record UpdateStudyDrawingCommand(int Id, StudyDrawingFormDto Dto) : IRequest<StudyDrawingDto>;
}
