using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Complaints.Commands.Create
{
    public record CreateSupervisionComplaintCommand(SupervisionComplaintFormDto Dto) : IRequest<SupervisionComplaintDto>;
}
