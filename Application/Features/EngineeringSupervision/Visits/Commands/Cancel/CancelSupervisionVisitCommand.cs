using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Visits.Commands.Cancel
{
    public record CancelSupervisionVisitCommand(int Id, SupervisionReasonDto Dto) : IRequest<SupervisionVisitDto>;
}
