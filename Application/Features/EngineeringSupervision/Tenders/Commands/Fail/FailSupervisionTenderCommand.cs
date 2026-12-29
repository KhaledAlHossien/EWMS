using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.Fail
{
    public record FailSupervisionTenderCommand(int Id, SupervisionTenderCloseDto Dto) : IRequest<SupervisionTenderDto>;
}
