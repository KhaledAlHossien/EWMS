using Domain.Enums.SystemSettings;

namespace Application.DTOs.Response.SystemSettings
{
    /// <summary>رسالة من مكتبة اليوم (GET WelcomeMessages/Today) و«{الاسم}» مستبدل مسبقاً</summary>
    public class TodayWelcomeMessageDto
    {
        public int Id { get; set; }
        public WorkdayPeriod Period { get; set; }
        public WelcomeMessageCategory Category { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string? Source { get; set; }
    }
}
