using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Visits.Commands.Create
{
    public record CreateSupervisionVisitCommand(SupervisionVisitFormDto Dto) : IRequest<SupervisionVisitDto>;
}
