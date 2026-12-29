using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.Extend
{
    public record ExtendSupervisionTenderCommand(int Id, SupervisionTenderExtendDto Dto) : IRequest<SupervisionTenderDto>;
}
