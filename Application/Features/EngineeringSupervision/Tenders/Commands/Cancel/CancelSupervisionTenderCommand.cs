using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.Cancel
{
    public record CancelSupervisionTenderCommand(int Id, SupervisionTenderCloseDto Dto) : IRequest<SupervisionTenderDto>;
}
