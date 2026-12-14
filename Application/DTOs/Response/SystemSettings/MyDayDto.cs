namespace Application.DTOs.Response.SystemSettings
{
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
}
