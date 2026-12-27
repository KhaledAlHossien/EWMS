using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Visits.Commands.SaveResults
{
    public record SaveSupervisionVisitResultsCommand(int Id, SupervisionVisitResultsDto Dto) : IRequest<SupervisionVisitDto>;
}
