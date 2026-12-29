using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.TenderAwards.Commands.Update
{
    public record UpdateSupervisionTenderAwardCommand(int Id, SupervisionTenderAwardFormDto Dto) : IRequest<SupervisionTenderAwardDto>;
}
