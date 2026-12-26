using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Settings.Commands.Update
{
    public record UpdateSupervisionSettingsCommand(SupervisionSettingsFormDto Dto) : IRequest<SupervisionSettingsDto>;
}
