using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.Announce
{
    public record AnnounceSupervisionTenderCommand(int Id, SupervisionTenderAnnounceDto Dto) : IRequest<SupervisionTenderDto>;
}
