using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.Update
{
    public record UpdateSupervisionTenderCommand(int Id, SupervisionTenderFormDto Dto) : IRequest<SupervisionTenderDto>;
}
