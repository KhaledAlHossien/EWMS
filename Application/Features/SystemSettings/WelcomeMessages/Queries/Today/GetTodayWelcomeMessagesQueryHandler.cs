using Application.DTOs.Response.SystemSettings;
using Application.Features.SystemSettings.Workday;
using Application.Interfaces.Identity;
using Application.Interfaces.SystemSettings;
using MediatR;

namespace Application.Features.SystemSettings.WelcomeMessages.Queries.Today
{
    /// <summary>
    /// مكتبة اليوم (طلب الواجهة 2026-12-05): الرسائل المفعّلة التي يطابق قناعُ أيامها اليومَ المحلي ويطابق موسمُها
    /// كونَ اليوم من رمضان أم لا (حسب إعدادات الدوام)، و«{الاسم}» مستبدل باسم المستخدم. تختار الواجهة منها حسب الفترة.
    /// </summary>
    public class GetTodayWelcomeMessagesQueryHandler : IRequestHandler<GetTodayWelcomeMessagesQuery, List<TodayWelcomeMessageDto>>
    {
        private readonly IWelcomeMessageService _messages;
        private readonly IWorkdaySettingsService _settings;
        private readonly ICurrentUserService _currentUser;

        public GetTodayWelcomeMessagesQueryHandler(IWelcomeMessageService messages, IWorkdaySettingsService settings, ICurrentUserService currentUser)
        {
            _messages = messages;
            _settings = settings;
            _currentUser = currentUser;
        }

        public async Task<List<TodayWelcomeMessageDto>> Handle(GetTodayWelcomeMessagesQuery request, CancellationToken ct)
        {
            var user = await _currentUser.GetUserAsync();
            var today = DateTime.Today;
            var isRamadan = WorkdayCalendar.IsRamadan(await _settings.GetAsync(), today);
            var list = await _messages.GetActiveForDayAsync(today.DayOfWeek, isRamadan);
            return list.Select(m => WelcomeMessageSupport.ForToday(m, user.FullName)).ToList();
        }
    }
}
