using Application.DTOs.Request;
using Application.DTOs.Response;
using MediatR;

namespace Application.Features.SystemSettings.Workday.Settings.Commands.Update
{
    public record UpdateWorkdaySettingsCommand(WorkdaySettingsRequestDto Dto) : IRequest<WorkdaySettingsResponseDto>;
}
