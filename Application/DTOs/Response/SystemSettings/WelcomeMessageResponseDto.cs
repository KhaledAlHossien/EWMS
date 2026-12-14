using Domain.Enums.SystemSettings;

namespace Application.DTOs.Response.SystemSettings
{
    public class WelcomeMessageResponseDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public bool IsActive { get; set; }

        public WorkdayPeriod Period { get; set; }
        public string PeriodName { get; set; } = string.Empty;
        public WelcomeMessageCategory Category { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public int DaysOfWeek { get; set; }
        public string? Source { get; set; }
        public MessageSeason Season { get; set; }
        public string SeasonName { get; set; } = string.Empty;
        /// <summary>من مكتبة النظام: تُعدَّل وتُعطَّل ولا تُحذف</summary>
        public bool IsSystem { get; set; }

        public DateTime CreatedAt { get; set; }      // UTC
        public DateTime? UpdatedAt { get; set; }     // UTC
    }
}
