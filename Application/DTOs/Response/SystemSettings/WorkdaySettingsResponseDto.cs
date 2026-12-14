using Application.DTOs.Request.SystemSettings;

namespace Application.DTOs.Response.SystemSettings
{
    /// <summary>إعدادات الدوام ومواقيت الصلاة كما تقرؤها الواجهة (GET WorkdaySettings/Get، لأي مستخدم مسجّل)</summary>
    public class WorkdaySettingsResponseDto : WorkdaySettingsRequestDto
    {
        public string CalcMethodName { get; set; } = string.Empty;
        /// <summary>معاملات الطريقة المختارة لتحسب بها الواجهة (قبل التعديل اليدوي بالدقائق)</summary>
        public PrayerMethodParamsDto CalcMethodParams { get; set; } = new();
        public string AsrMethodName { get; set; } = string.Empty;
        public DateTime? UpdatedAt { get; set; }      // UTC
        public string? UpdatedByName { get; set; }
    }
}
