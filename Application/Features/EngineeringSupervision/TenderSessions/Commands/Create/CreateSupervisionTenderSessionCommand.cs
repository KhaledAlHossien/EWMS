using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.TenderSessions.Commands.Create
{
    public record CreateSupervisionTenderSessionCommand(SupervisionTenderSessionFormDto Dto) : IRequest<SupervisionTenderSessionDto>;
}
