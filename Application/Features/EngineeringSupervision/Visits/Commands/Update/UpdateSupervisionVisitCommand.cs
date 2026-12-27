using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Visits.Commands.Update
{
    public record UpdateSupervisionVisitCommand(int Id, SupervisionVisitFormDto Dto) : IRequest<SupervisionVisitDto>;
}
