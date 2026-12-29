using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Complaints.Commands.Decide
{
    public record DecideSupervisionComplaintCommand(int Id, SupervisionComplaintDecisionDto Dto) : IRequest<SupervisionComplaintDto>;
}
