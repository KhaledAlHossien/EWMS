using Domain.Entities.SystemSettings;
using Domain.Entities.Vacations;
using Domain.Enums.SystemSettings;

namespace Application.Features.SystemSettings.Workday
{
    /// <summary>
    /// قواعد اليوم المشتركة بين رسائل الدوام (Today ورسالة الدخول) و«يومي» (MyDay) وإعدادات الدوام — مصدر واحد.
    /// ترميز الأيام: الأحد 1، الإثنين 2، الثلاثاء 4، الأربعاء 8، الخميس 16، الجمعة 32، السبت 64 (0 في الرسالة = كل الأيام).
    /// </summary>
    public static class WorkdayCalendar
    {
        public const int AllDays = 127;

        /// <summary>بِت اليوم في القناع (DayOfWeek.Sunday = 0 → 1)</summary>
        public static int DayBit(DayOfWeek day) => 1 << (int)day;

        public static bool HasDay(int mask, DayOfWeek day) => (mask & DayBit(day)) != 0;

        /// <summary>تُعرض الرسالة في هذا اليوم: قناعها 0 (كل الأيام) أو يحوي اليوم</summary>
        public static bool MessageMatchesDay(int daysOfWeek, DayOfWeek day) => daysOfWeek == 0 || HasDay(daysOfWeek, day);

        public static bool SeasonMatches(MessageSeason season, bool isRamadan) => season switch
        {
            MessageSeason.Ramadan => isRamadan,
            MessageSeason.NotRamadan => !isRamadan,
            _ => true
        };

        /// <summary>اليوم من رمضان: الإعداد مفعّل وتاريخا البداية والنهاية مدخلان ويقع اليوم بينهما (شاملة)</summary>
        public static bool IsRamadan(WorkdaySettings s, DateTime date)
        {
            if (!s.RamadanEnabled || s.RamadanStart is not { } start || s.RamadanEnd is not { } end) return false;
            var d = DateOnly.FromDateTime(date);
            return d >= start && d <= end;
        }

        /// <summary>يوم عمل = من أيام الدوام في الإعدادات وليس من أيام العطل الرسمية</summary>
        public static bool IsWorkDay(WorkdaySettings s, DateTime date, IReadOnlyCollection<PublicHoliday> holidays) =>
            HasDay(s.WorkDays, date.DayOfWeek) && HolidayOn(holidays, date) == null;

        public static PublicHoliday? HolidayOn(IEnumerable<PublicHoliday> holidays, DateTime date) =>
            holidays.FirstOrDefault(h => h.StartDate.Date <= date.Date && h.EndDate.Date >= date.Date);

        /// <summary>آخر يوم عمل قبل التاريخ (null إن لم يوجد خلال المدة المحمّلة)</summary>
        public static DateTime? LastWorkDayBefore(WorkdaySettings s, DateTime date, IReadOnlyCollection<PublicHoliday> holidays, int maxDays = 60)
        {
            for (var d = date.Date.AddDays(-1); d >= date.Date.AddDays(-maxDays); d = d.AddDays(-1))
                if (IsWorkDay(s, d, holidays)) return d;
            return null;
        }

        /// <summary>أول يوم عمل بعد التاريخ (null إن لم يوجد خلال المدة المحمّلة)</summary>
        public static DateTime? NextWorkDayAfter(WorkdaySettings s, DateTime date, IReadOnlyCollection<PublicHoliday> holidays, int maxDays = 60)
        {
            for (var d = date.Date.AddDays(1); d <= date.Date.AddDays(maxDays); d = d.AddDays(1))
                if (IsWorkDay(s, d, holidays)) return d;
            return null;
        }

        // ==================== طريقة حساب المواقيت ====================

        /// <summary>معاملات طريقة الحساب كما تحتاجها الواجهة: زاوية الفجر، وزاوية العشاء أو مدته بعد المغرب</summary>
        public sealed record PrayerMethodInfo(string Name, double FajrAngle, double? IshaAngle, int? IshaMinutesAfterMaghrib, int? IshaMinutesAfterMaghribInRamadan);

        public static PrayerMethodInfo MethodInfo(PrayerCalcMethod method) => method switch
        {
            PrayerCalcMethod.UmmAlQura => new("جامعة أم القرى", 18.5, null, 90, 120),
            _ => new("رابطة العالم الإسلامي", 18, 17, null, null)
        };

        public static string AsrMethodName(AsrJuristicMethod method) =>
            method == AsrJuristicMethod.Hanafi ? "الحنفي (ظل المثلين)" : "الجمهور (ظل المثل)";
    }
}
