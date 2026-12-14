using Application.DTOs.Response.SystemSettings;
using MediatR;

namespace Application.Features.SystemSettings.Workday.Settings.Queries.Get
{
    public record GetWorkdaySettingsQuery : IRequest<WorkdaySettingsResponseDto>;
}
