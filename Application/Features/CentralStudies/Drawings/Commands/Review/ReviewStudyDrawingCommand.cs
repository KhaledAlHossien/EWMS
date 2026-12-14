using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Drawings.Commands.Review
{
    public record ReviewStudyDrawingCommand(int Id, StudyDrawingReviewDto Dto) : IRequest<StudyDrawingDto>;
}
