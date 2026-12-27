using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Acceptances.Commands.Create
{
    public record CreateSupervisionAcceptanceCommand(SupervisionAcceptanceFormDto Dto) : IRequest<SupervisionAcceptanceDto>;
}
