using Domain.Enums.SystemSettings;

namespace Application.DTOs.Request.SystemSettings
{
    /// <summary>تعديل إعدادات الدوام ومواقيت الصلاة (صف المؤسسة الواحد). الأوقات "HH:mm" والتواريخ "yyyy-MM-dd"</summary>
    public class WorkdaySettingsRequestDto
    {
        public TimeOnly WorkStart { get; set; }
        public TimeOnly WorkEnd { get; set; }
        public int WorkDays { get; set; }

        public bool RamadanEnabled { get; set; }
        public DateOnly? RamadanStart { get; set; }
        public DateOnly? RamadanEnd { get; set; }
        public TimeOnly? RamadanWorkStart { get; set; }
        public TimeOnly? RamadanWorkEnd { get; set; }

        public string City { get; set; } = string.Empty;
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public int UtcOffsetMinutes { get; set; }
        /// <summary>2 = رابطة العالم الإسلامي، 4 = جامعة أم القرى</summary>
        public PrayerCalcMethod CalcMethod { get; set; }
        /// <summary>1 = الجمهور، 2 = الحنفي</summary>
        public AsrJuristicMethod AsrMethod { get; set; }

        public int FajrAdjust { get; set; }
        public int SunriseAdjust { get; set; }
        public int DhuhrAdjust { get; set; }
        public int AsrAdjust { get; set; }
        public int MaghribAdjust { get; set; }
        public int IshaAdjust { get; set; }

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
    }
}
