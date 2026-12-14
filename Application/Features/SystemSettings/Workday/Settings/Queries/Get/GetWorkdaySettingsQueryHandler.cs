using Application.DTOs.Response.SystemSettings;
using Application.Interfaces.Identity;
using Application.Interfaces.SystemSettings;
using MediatR;

namespace Application.Features.SystemSettings.Workday.Settings.Queries.Get
{
    /// <summary>القراءة متاحة لكل مستخدم مسجّل: الواجهة تحسب المواقيت والفترات لكل موظف منها</summary>
    public class GetWorkdaySettingsQueryHandler : IRequestHandler<GetWorkdaySettingsQuery, WorkdaySettingsResponseDto>
    {
        private readonly IWorkdaySettingsService _settings;
        private readonly IUserService _users;

        public GetWorkdaySettingsQueryHandler(IWorkdaySettingsService settings, IUserService users)
        {
            _settings = settings;
            _users = users;
        }

        public async Task<WorkdaySettingsResponseDto> Handle(GetWorkdaySettingsQuery request, CancellationToken ct) =>
            await WorkdaySettingsSupport.ToDtoAsync(await _settings.GetAsync(), _users);
    }
}
