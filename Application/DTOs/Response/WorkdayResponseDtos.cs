using Application.DTOs.Request;
using Domain.Enums;

namespace Application.DTOs.Response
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

    /// <summary>
    /// زاوية الفجر، وزاوية العشاء أو مدته بعد المغرب. رابطة العالم الإسلامي: 18° / 17°.
    /// جامعة أم القرى: 18.5° / العشاء بعد المغرب بـ 90 دقيقة (120 في رمضان).
    /// </summary>
    public class PrayerMethodParamsDto
    {
        public double FajrAngle { get; set; }
        public double? IshaAngle { get; set; }
        public int? IshaMinutesAfterMaghrib { get; set; }
        public int? IshaMinutesAfterMaghribInRamadan { get; set; }
    }

    /// <summary>«يومي» (GET Workday/MyDay): بيانات اليوم الخاصة بالمستخدم الحالي</summary>
    public class MyDayDto
    {
        /// <summary>التاريخ المحلي للخادم</summary>
        public DateOnly Date { get; set; }
        /// <summary>من أيام الدوام وليس عطلة رسمية</summary>
        public bool IsWorkDay { get; set; }
        public bool IsRamadan { get; set; }
        /// <summary>العطلة الرسمية التي يقع فيها اليوم، أو null</summary>
        public MyDayHolidayDto? Holiday { get; set; }
        /// <summary>أقرب عطلة رسمية تبدأ خلال 30 يوماً بعد اليوم، أو null</summary>
        public MyDayNextHolidayDto? NextHoliday { get; set; }
        /// <summary>في أول يوم عمل بعد إجازة معتمدة فقط، وإلا null</summary>
        public MyDayVacationDto? ReturnedFromVacation { get; set; }
        public MyDayTasksDto Tasks { get; set; } = new();
    }

    public class MyDayHolidayDto
    {
        public string Name { get; set; } = string.Empty;
        public DateOnly EndDate { get; set; }
    }

    public class MyDayNextHolidayDto
    {
        public string Name { get; set; } = string.Empty;
        public DateOnly StartDate { get; set; }
        public int DaysLeft { get; set; }
    }

    public class MyDayVacationDto
    {
        public string VacationType { get; set; } = string.Empty;
        public DateOnly EndDate { get; set; }
        /// <summary>أيام العمل في الإجازة (VacDayCount)</summary>
        public int Days { get; set; }
    }

    /// <summary>مهام لوحة المهام المسندة إليه شخصياً (AssigneeUserId) لملخص نهاية الدوام</summary>
    public class MyDayTasksDto
    {
        public int DoneToday { get; set; }
        public int InReview { get; set; }
        /// <summary>Todo + InProgress</summary>
        public int Open { get; set; }
        /// <summary>مفتوحة وموعدها أول يوم عمل قادم</summary>
        public int DueTomorrow { get; set; }
        /// <summary>مفتوحة وموعدها قبل اليوم</summary>
        public int Overdue { get; set; }
    }
}
