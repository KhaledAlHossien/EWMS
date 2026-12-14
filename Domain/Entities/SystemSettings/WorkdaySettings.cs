using Domain.Enums.SystemSettings;

namespace Domain.Entities.SystemSettings
{
    /// <summary>
    /// إعدادات الدوام ومواقيت الصلاة للمؤسسة كلها (طلب الواجهة 2026-12-05): صف واحد Id = 1 تُنشئه الـ migration.
    /// الخادم يخزّنها فقط؛ الحساب الفلكي للمواقيت والعدّادات واختيار الرسالة حسب الوقت في الواجهة.
    /// الأوقات بالتوقيت المحلي (Asia/Damascus).
    /// </summary>
    public class WorkdaySettings
    {
        public const int SingletonId = 1;

        public int Id { get; set; }

        public TimeOnly WorkStart { get; set; }
        public TimeOnly WorkEnd { get; set; }
        /// <summary>أيام الدوام، بترميز WelcomeMessage.DaysOfWeek (31 = الأحد إلى الخميس)</summary>
        public int WorkDays { get; set; }

        public bool RamadanEnabled { get; set; }
        /// <summary>يدخلهما المسؤول كل سنة (الرؤية قد تخالف الحساب بيوم)</summary>
        public DateOnly? RamadanStart { get; set; }
        public DateOnly? RamadanEnd { get; set; }
        public TimeOnly? RamadanWorkStart { get; set; }
        public TimeOnly? RamadanWorkEnd { get; set; }

        /// <summary>للعرض فقط</summary>
        public string City { get; set; } = string.Empty;
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public int UtcOffsetMinutes { get; set; }
        public PrayerCalcMethod CalcMethod { get; set; }
        public AsrJuristicMethod AsrMethod { get; set; }

        // تعديل يدوي بالدقائق لكل وقت لمطابقة تقويم وزارة الأوقاف (−30..+30)
        public int FajrAdjust { get; set; }
        public int SunriseAdjust { get; set; }
        public int DhuhrAdjust { get; set; }
        public int AsrAdjust { get; set; }
        public int MaghribAdjust { get; set; }
        public int IshaAdjust { get; set; }

        // المدة بين الأذان والإقامة بالدقائق
        public int FajrIqamaMinutes { get; set; }
        public int DhuhrIqamaMinutes { get; set; }
        public int AsrIqamaMinutes { get; set; }
        public int MaghribIqamaMinutes { get; set; }
        public int IshaIqamaMinutes { get; set; }

        public int PrayerReminderMinutes { get; set; }
        public bool PrayerRemindersEnabled { get; set; }
        public bool HealthRemindersEnabled { get; set; }
        public int HealthReminderEveryMinutes { get; set; }
        public bool EndOfDaySummaryEnabled { get; set; }

        public DateTime? UpdatedAt { get; set; }     // UTC
        /// <summary>بلا FK (لا يمنع حذف المستخدم)</summary>
        public int? UpdatedByUserId { get; set; }

        /// <summary>القيم الافتراضية (الـ migration تُدخل الصف نفسه): دمشق، 8:00–15:30 من الأحد إلى الخميس، رابطة العالم الإسلامي</summary>
        public static WorkdaySettings Defaults() => new()
        {
            Id = SingletonId,
            WorkStart = new TimeOnly(8, 0),
            WorkEnd = new TimeOnly(15, 30),
            WorkDays = 31,
            RamadanEnabled = true,
            RamadanWorkStart = new TimeOnly(9, 0),
            RamadanWorkEnd = new TimeOnly(14, 0),
            City = "دمشق",
            Latitude = 33.5138,
            Longitude = 36.2765,
            UtcOffsetMinutes = 180,
            CalcMethod = PrayerCalcMethod.MuslimWorldLeague,
            AsrMethod = AsrJuristicMethod.Standard,
            FajrIqamaMinutes = 20,
            DhuhrIqamaMinutes = 15,
            AsrIqamaMinutes = 10,
            MaghribIqamaMinutes = 5,
            IshaIqamaMinutes = 10,
            PrayerReminderMinutes = 15,
            PrayerRemindersEnabled = true,
            HealthRemindersEnabled = true,
            HealthReminderEveryMinutes = 120,
            EndOfDaySummaryEnabled = true
        };
    }
}
