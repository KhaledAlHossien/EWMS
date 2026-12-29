using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.StartOpening
{
    public record StartSupervisionTenderOpeningCommand(int Id, SupervisionStepDto Dto) : IRequest<SupervisionTenderDto>;
}
