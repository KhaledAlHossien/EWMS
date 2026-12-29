using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.Create
{
    public record CreateSupervisionTenderCommand(SupervisionTenderFormDto Dto) : IRequest<SupervisionTenderDto>;
}
