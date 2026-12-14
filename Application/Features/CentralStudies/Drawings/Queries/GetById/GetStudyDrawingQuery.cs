using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Drawings.Queries.GetById
{
    public record GetStudyDrawingQuery(int Id) : IRequest<StudyDrawingDto>;
}
