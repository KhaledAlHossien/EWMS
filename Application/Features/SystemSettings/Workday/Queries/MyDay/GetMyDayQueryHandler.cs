using Application.DTOs.Response.SystemSettings;
using Application.Interfaces.Identity;
using Application.Interfaces.SystemSettings;
using Application.Interfaces.Vacations;
using MediatR;

namespace Application.Features.SystemSettings.Workday.Queries.MyDay
{
    /// <summary>
    /// «يومي» (طلب الواجهة 2026-12-05) — البيانات تخص المستخدم الحالي وحده، فلا صلاحية خاصة.
    /// اليوم = التاريخ المحلي للخادم (Asia/Damascus). يوم العمل من WorkDays في الإعدادات والعطل الرسمية.
    /// العودة من إجازة: إجازة معتمدة آخر مقطع منها بين آخر يوم عمل قبل اليوم وأمس، وتظهر في أول يوم عمل بعدها فقط.
    /// </summary>
    public class GetMyDayQueryHandler : IRequestHandler<GetMyDayQuery, MyDayDto>
    {
        /// <summary>العطلة القادمة تُذكر إن بدأت خلال هذه المدة</summary>
        public const int NextHolidayWindowDays = 30;
        private const int LookBackDays = 60;

        private readonly IWorkdaySettingsService _settings;
        private readonly IPublicHolidayService _holidays;
        private readonly IWorkdayService _workday;
        private readonly ICurrentUserService _currentUser;

        public GetMyDayQueryHandler(IWorkdaySettingsService settings, IPublicHolidayService holidays, IWorkdayService workday, ICurrentUserService currentUser)
        {
            _settings = settings;
            _holidays = holidays;
            _workday = workday;
            _currentUser = currentUser;
        }

        public async Task<MyDayDto> Handle(GetMyDayQuery request, CancellationToken ct) =>
            await BuildAsync(DateTime.Now);

        /// <summary>منفصلة عن Handle كي تُختبر بتاريخ ثابت</summary>
        public async Task<MyDayDto> BuildAsync(DateTime localNow)
        {
            var userId = _currentUser.UserId;
            var today = localNow.Date;
            var settings = await _settings.GetAsync();
            var holidays = await _holidays.GetBetweenAsync(today.AddDays(-LookBackDays), today.AddDays(LookBackDays));

            var isWorkDay = WorkdayCalendar.IsWorkDay(settings, today, holidays);
            var current = WorkdayCalendar.HolidayOn(holidays, today);
            var next = holidays
                .Where(h => h.StartDate.Date > today && h.StartDate.Date <= today.AddDays(NextHolidayWindowDays))
                .OrderBy(h => h.StartDate)
                .FirstOrDefault();

            MyDayVacationDto? returned = null;
            if (isWorkDay && WorkdayCalendar.LastWorkDayBefore(settings, today, holidays, LookBackDays) is { } lastWorkDay)
                returned = await _workday.GetVacationEndedBetweenAsync(userId, lastWorkDay, today.AddDays(-1));

            // حدود اليوم المحلي بالـ UTC (CompletedAt مخزّن بالـ UTC)
            var doneFromUtc = DateTime.SpecifyKind(today, DateTimeKind.Local).ToUniversalTime();
            var doneToUtc = DateTime.SpecifyKind(today.AddDays(1), DateTimeKind.Local).ToUniversalTime();
            var tasks = await _workday.GetTaskCountsAsync(userId, today,
                WorkdayCalendar.NextWorkDayAfter(settings, today, holidays, LookBackDays), doneFromUtc, doneToUtc);

            return new MyDayDto
            {
                Date = DateOnly.FromDateTime(today),
                IsWorkDay = isWorkDay,
                IsRamadan = WorkdayCalendar.IsRamadan(settings, today),
                Holiday = current == null ? null : new MyDayHolidayDto { Name = current.Name, EndDate = DateOnly.FromDateTime(current.EndDate) },
                NextHoliday = next == null ? null : new MyDayNextHolidayDto
                {
                    Name = next.Name,
                    StartDate = DateOnly.FromDateTime(next.StartDate),
                    DaysLeft = (next.StartDate.Date - today).Days
                },
                ReturnedFromVacation = returned,
                Tasks = tasks
            };
        }
    }
}
