using Application.DTOs.Response.SystemSettings;
using Application.Interfaces.Identity;
using Application.Interfaces.SystemSettings;
using MediatR;

namespace Application.Features.SystemSettings.Workday.Settings.Commands.Update
{
    /// <summary>تعديل إعدادات المؤسسة (صلاحية EditWorkdaySettings) مع اسم من عدّل ووقته</summary>
    public class UpdateWorkdaySettingsCommandHandler : IRequestHandler<UpdateWorkdaySettingsCommand, WorkdaySettingsResponseDto>
    {
        private readonly IWorkdaySettingsService _settings;
        private readonly IUserService _users;
        private readonly ICurrentUserService _currentUser;

        public UpdateWorkdaySettingsCommandHandler(IWorkdaySettingsService settings, IUserService users, ICurrentUserService currentUser)
        {
            _settings = settings;
            _users = users;
            _currentUser = currentUser;
        }

        public async Task<WorkdaySettingsResponseDto> Handle(UpdateWorkdaySettingsCommand request, CancellationToken ct)
        {
            var settings = await _settings.GetAsync();
            WorkdaySettingsSupport.Apply(settings, request.Dto);
            settings.UpdatedAt = DateTime.UtcNow;
            settings.UpdatedByUserId = _currentUser.UserId;
            await _settings.SaveAsync(settings);
            return await WorkdaySettingsSupport.ToDtoAsync(settings, _users);
        }
    }
}
