using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.ReturnToDraft
{
    public record ReturnSupervisionTenderCommand(int Id, SupervisionReasonDto Dto) : IRequest<SupervisionTenderDto>;
}
