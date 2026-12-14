using Application.DTOs.Request.SystemSettings;
using Application.DTOs.Response.SystemSettings;
using MediatR;

namespace Application.Features.SystemSettings.Workday.Settings.Commands.Update
{
    public record UpdateWorkdaySettingsCommand(WorkdaySettingsRequestDto Dto) : IRequest<WorkdaySettingsResponseDto>;
}
