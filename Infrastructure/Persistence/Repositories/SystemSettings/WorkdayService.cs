using Application.DTOs.Response.SystemSettings;
using Application.Interfaces.SystemSettings;
using Domain.Enums.AssignedTasks;
using Domain.Enums.Vacations;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.SystemSettings
{
    /// <summary>«يومي»: استعلامات عدّ خفيفة بلا تتبّع (تطلبها الواجهة عند فتح التطبيق ثم قبل نهاية الدوام)</summary>
    public class WorkdayService : IWorkdayService
    {
        private readonly DataContext _context;

        public WorkdayService(DataContext context)
        {
            _context = context;
        }

        public async Task<MyDayVacationDto?> GetVacationEndedBetweenAsync(int userId, DateTime from, DateTime to)
        {
            var fromDay = from.Date;
            var toDayEnd = to.Date.AddDays(1);
            var row = await _context.Vacation.AsNoTracking()
                .Where(v => v.UserId == userId && v.Status == VacationStatus.Approved && v.Segments.Any())
                .Select(v => new
                {
                    TypeName = v.VacationType.Name,
                    End = v.Segments.Max(s => s.EndDate),
                    Days = v.VacDayCount
                })
                .Where(v => v.End >= fromDay && v.End < toDayEnd)
                .OrderByDescending(v => v.End)
                .FirstOrDefaultAsync();
            return row == null ? null : new MyDayVacationDto
            {
                VacationType = row.TypeName,
                EndDate = DateOnly.FromDateTime(row.End),
                Days = row.Days
            };
        }

        public async Task<MyDayTasksDto> GetTaskCountsAsync(int userId, DateTime today, DateTime? nextWorkDay, DateTime doneFromUtc, DateTime doneToUtc)
        {
            var day = today.Date;
            var next = nextWorkDay?.Date;
            var nextEnd = next?.AddDays(1);
            var counts = await _context.AssignedTasks.AsNoTracking()
                .Where(t => t.AssigneeUserId == userId)
                .GroupBy(t => 1)
                .Select(g => new MyDayTasksDto
                {
                    DoneToday = g.Count(t => t.Status == AssignedTaskStatus.Done && t.CompletedAt >= doneFromUtc && t.CompletedAt < doneToUtc),
                    InReview = g.Count(t => t.Status == AssignedTaskStatus.InReview),
                    Open = g.Count(t => t.Status == AssignedTaskStatus.Todo || t.Status == AssignedTaskStatus.InProgress),
                    DueTomorrow = g.Count(t => (t.Status == AssignedTaskStatus.Todo || t.Status == AssignedTaskStatus.InProgress)
                        && next != null && t.DueDate >= next && t.DueDate < nextEnd),
                    Overdue = g.Count(t => (t.Status == AssignedTaskStatus.Todo || t.Status == AssignedTaskStatus.InProgress)
                        && t.DueDate < day)
                })
                .FirstOrDefaultAsync();
            return counts ?? new MyDayTasksDto();
        }
    }
}
