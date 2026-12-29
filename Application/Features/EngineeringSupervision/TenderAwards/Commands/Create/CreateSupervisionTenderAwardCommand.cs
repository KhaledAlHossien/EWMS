using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.TenderAwards.Commands.Create
{
    public record CreateSupervisionTenderAwardCommand(SupervisionTenderAwardFormDto Dto) : IRequest<SupervisionTenderAwardDto>;
}
