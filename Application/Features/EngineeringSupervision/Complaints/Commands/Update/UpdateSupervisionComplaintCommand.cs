using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Complaints.Commands.Update
{
    public record UpdateSupervisionComplaintCommand(int Id, SupervisionComplaintFormDto Dto) : IRequest<SupervisionComplaintDto>;
}
