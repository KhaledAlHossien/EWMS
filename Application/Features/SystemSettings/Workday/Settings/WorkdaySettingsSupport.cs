using Application.DTOs.Request.SystemSettings;
using Application.DTOs.Response.SystemSettings;
using Application.Interfaces.Identity;
using Domain.Entities.SystemSettings;

namespace Application.Features.SystemSettings.Workday.Settings
{
    /// <summary>تحويل إعدادات الدوام إلى ردّ القراءة ونسخ النموذج إليها (مشترك بين Get و Update)</summary>
    public static class WorkdaySettingsSupport
    {
        public static async Task<WorkdaySettingsResponseDto> ToDtoAsync(WorkdaySettings s, IUserService users)
        {
            var method = WorkdayCalendar.MethodInfo(s.CalcMethod);
            var dto = new WorkdaySettingsResponseDto
            {
                WorkStart = s.WorkStart,
                WorkEnd = s.WorkEnd,
                WorkDays = s.WorkDays,
                RamadanEnabled = s.RamadanEnabled,
                RamadanStart = s.RamadanStart,
                RamadanEnd = s.RamadanEnd,
                RamadanWorkStart = s.RamadanWorkStart,
                RamadanWorkEnd = s.RamadanWorkEnd,
                City = s.City,
                Latitude = s.Latitude,
                Longitude = s.Longitude,
                UtcOffsetMinutes = s.UtcOffsetMinutes,
                CalcMethod = s.CalcMethod,
                CalcMethodName = method.Name,
                CalcMethodParams = new PrayerMethodParamsDto
                {
                    FajrAngle = method.FajrAngle,
                    IshaAngle = method.IshaAngle,
                    IshaMinutesAfterMaghrib = method.IshaMinutesAfterMaghrib,
                    IshaMinutesAfterMaghribInRamadan = method.IshaMinutesAfterMaghribInRamadan
                },
                AsrMethod = s.AsrMethod,
                AsrMethodName = WorkdayCalendar.AsrMethodName(s.AsrMethod),
                FajrAdjust = s.FajrAdjust,
                SunriseAdjust = s.SunriseAdjust,
                DhuhrAdjust = s.DhuhrAdjust,
                AsrAdjust = s.AsrAdjust,
                MaghribAdjust = s.MaghribAdjust,
                IshaAdjust = s.IshaAdjust,
                FajrIqamaMinutes = s.FajrIqamaMinutes,
                DhuhrIqamaMinutes = s.DhuhrIqamaMinutes,
                AsrIqamaMinutes = s.AsrIqamaMinutes,
                MaghribIqamaMinutes = s.MaghribIqamaMinutes,
                IshaIqamaMinutes = s.IshaIqamaMinutes,
                PrayerReminderMinutes = s.PrayerReminderMinutes,
                PrayerRemindersEnabled = s.PrayerRemindersEnabled,
                HealthRemindersEnabled = s.HealthRemindersEnabled,
                HealthReminderEveryMinutes = s.HealthReminderEveryMinutes,
                EndOfDaySummaryEnabled = s.EndOfDaySummaryEnabled,
                UpdatedAt = s.UpdatedAt
            };
            if (s.UpdatedByUserId is { } by)
                dto.UpdatedByName = (await users.GetByIdAsync(by))?.FullName;   // بلا FK: المحذوف يظهر بلا اسم
            return dto;
        }

        public static void Apply(WorkdaySettings s, WorkdaySettingsRequestDto d)
        {
            s.WorkStart = d.WorkStart;
            s.WorkEnd = d.WorkEnd;
            s.WorkDays = d.WorkDays;
            s.RamadanEnabled = d.RamadanEnabled;
            s.RamadanStart = d.RamadanStart;
            s.RamadanEnd = d.RamadanEnd;
            s.RamadanWorkStart = d.RamadanWorkStart;
            s.RamadanWorkEnd = d.RamadanWorkEnd;
            s.City = d.City.Trim();
            s.Latitude = d.Latitude;
            s.Longitude = d.Longitude;
            s.UtcOffsetMinutes = d.UtcOffsetMinutes;
            s.CalcMethod = d.CalcMethod;
            s.AsrMethod = d.AsrMethod;
            s.FajrAdjust = d.FajrAdjust;
            s.SunriseAdjust = d.SunriseAdjust;
            s.DhuhrAdjust = d.DhuhrAdjust;
            s.AsrAdjust = d.AsrAdjust;
            s.MaghribAdjust = d.MaghribAdjust;
            s.IshaAdjust = d.IshaAdjust;
            s.FajrIqamaMinutes = d.FajrIqamaMinutes;
            s.DhuhrIqamaMinutes = d.DhuhrIqamaMinutes;
            s.AsrIqamaMinutes = d.AsrIqamaMinutes;
            s.MaghribIqamaMinutes = d.MaghribIqamaMinutes;
            s.IshaIqamaMinutes = d.IshaIqamaMinutes;
            s.PrayerReminderMinutes = d.PrayerReminderMinutes;
            s.PrayerRemindersEnabled = d.PrayerRemindersEnabled;
            s.HealthRemindersEnabled = d.HealthRemindersEnabled;
            s.HealthReminderEveryMinutes = d.HealthReminderEveryMinutes;
            s.EndOfDaySummaryEnabled = d.EndOfDaySummaryEnabled;
        }
    }
}
