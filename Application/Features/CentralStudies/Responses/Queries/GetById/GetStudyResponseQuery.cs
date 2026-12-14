using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Responses.Queries.GetById
{
    public record GetStudyResponseQuery(int Id) : IRequest<StudyResponseDto>;
}
