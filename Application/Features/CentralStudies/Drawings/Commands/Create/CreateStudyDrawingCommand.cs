using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Drawings.Commands.Create
{
    public record CreateStudyDrawingCommand(StudyDrawingFormDto Dto) : IRequest<StudyDrawingDto>;
}
