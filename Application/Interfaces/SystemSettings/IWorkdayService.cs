using Application.DTOs.Response.SystemSettings;

namespace Application.Interfaces.SystemSettings
{
    /// <summary>بيانات «يومي» الخاصة بالمستخدم (GET Workday/MyDay): استعلامات عدّ خفيفة بلا تتبّع</summary>
    public interface IWorkdayService
    {
        /// <summary>
        /// آخر إجازة معتمدة للمستخدم ينتهي آخر مقطع منها (VacationSegment) بين from و to (شاملة)، أو null.
        /// from = آخر يوم عمل قبل اليوم، to = أمس: فتظهر في أول يوم عمل بعد الإجازة فقط.
        /// </summary>
        Task<MyDayVacationDto?> GetVacationEndedBetweenAsync(int userId, DateTime from, DateTime to);

        /// <summary>
        /// أرقام مهام لوحة المهام المسندة إلى المستخدم نفسه (AssigneeUserId). today/nextWorkDay أيام محلية،
        /// و[doneFromUtc, doneToUtc) حدود اليوم المحلي بالـ UTC (CompletedAt مخزّن بالـ UTC)
        /// </summary>
        Task<MyDayTasksDto> GetTaskCountsAsync(int userId, DateTime today, DateTime? nextWorkDay, DateTime doneFromUtc, DateTime doneToUtc);
    }
}
