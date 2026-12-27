using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Acceptances.Commands.Update
{
    public record UpdateSupervisionAcceptanceCommand(int Id, SupervisionAcceptanceFormDto Dto) : IRequest<SupervisionAcceptanceDto>;
}
