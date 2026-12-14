namespace Application.DTOs.Response.SystemSettings
{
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
