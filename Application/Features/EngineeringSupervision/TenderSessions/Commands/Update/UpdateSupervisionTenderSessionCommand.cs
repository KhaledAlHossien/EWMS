using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.TenderSessions.Commands.Update
{
    public record UpdateSupervisionTenderSessionCommand(int Id, SupervisionTenderSessionFormDto Dto) : IRequest<SupervisionTenderSessionDto>;
}
