using Application.Interfaces.CentralStudies;
using Application.Interfaces.Identity;
using Application.Interfaces.Notifications;
using Domain.Entities.Notifications;
using Domain.Enums.Notifications;

namespace Application.Features.CentralStudies.Projects
{
    /// <summary>
    /// تذكيرات المشاريع الجارية (طلب الواجهة وقرار المستخدم 2026-12-20)، يستدعيها TaskReminderWorker كل دورة، بلا مستخدم حالي:
    /// - اقتراب النهاية المخططة: قبل 14 يوماً ثم قبل 3 أيام، مرة لكل تاريخ نهاية (تعديل النهاية يمسح العلامتين)، لمنسق المشروع
    ///   ومتابعي مشاريع الفرع ورئيس الفرع. إن فات موعد الـ14 (نهاية قريبة أصلاً) يُرسل إشعار الـ3 وحده.
    /// - بلوغ الإنجاز 80% (النسبة المحسوبة من مراحل العمل): لرئيس الفرع، مرة واحدة.
    /// </summary>
    public class StudyProjectReminders
    {
        public const int FirstNoticeDays = 14;
        public const int LastNoticeDays = 3;
        public const decimal ProgressNotice = 80;

        private readonly IStudyProjectService _projects;
        private readonly IUserPermissionService _permissions;
        private readonly INotificationService _notifications;

        public StudyProjectReminders(IStudyProjectService projects, IUserPermissionService permissions, INotificationService notifications)
        {
            _projects = projects;
            _permissions = permissions;
            _notifications = notifications;
        }

        public enum EndNotice { None, First, Last }

        /// <summary>أي إشعار نهاية يستحق الآن (قاعدة نقية للاختبار)</summary>
        public static EndNotice DueEndNotice(DateTime plannedEnd, DateTime today, DateTime? firstSent, DateTime? lastSent)
        {
            var days = (plannedEnd.Date - today.Date).Days;
            if (days < 0) return EndNotice.None;
            if (days <= LastNoticeDays) return lastSent == null ? EndNotice.Last : EndNotice.None;
            if (days <= FirstNoticeDays) return firstSent == null ? EndNotice.First : EndNotice.None;
            return EndNotice.None;
        }

        public async Task<int> RunAsync(DateTime now)
        {
            var sent = 0;
            foreach (var p in await _projects.GetReminderRowsAsync())
            {
                var label = $"{p.Code} — {p.Name}";
                var end = DueEndNotice(p.PlannedEndDate, now, p.EndIn14NotifiedAt, p.EndIn3NotifiedAt);
                var progress80 = p.Progress >= ProgressNotice && p.Progress80NotifiedAt == null;
                if (end == EndNotice.None && !progress80) continue;

                var notes = new List<Notification>();
                var heads = (await _permissions.GetUsersWithPermissionAsync(StudyPermissions.SignAsBranchHead, branchId: p.BranchId))
                    .Select(u => u.Id).ToList();
                if (end != EndNotice.None)
                {
                    var followers = (await _permissions.GetUsersWithPermissionAsync(StudyPermissions.FollowProjects, branchId: p.BranchId))
                        .Select(u => u.Id);
                    var days = (p.PlannedEndDate.Date - now.Date).Days;
                    var when = days == 0 ? "اليوم" : $"بعد {days} {(days <= 10 ? "أيام" : "يوماً")}";
                    var recipients = heads.Concat(followers).Concat(p.ManagerUserId is int m ? [m] : []).Distinct();
                    notes.AddRange(recipients.Select(id => Note(id, p.Id, "اقتراب نهاية مشروع دراسات",
                        $"{label}: تنتهي مدته المخططة {when} ({p.PlannedEndDate:yyyy/MM/dd}) — الإنجاز {p.Progress:0.#}%", now)));
                }
                if (progress80)
                    notes.AddRange(heads.Select(id => Note(id, p.Id, "اقترب إنجاز مشروع دراسات",
                        $"{label}: بلغ الإنجاز {p.Progress:0.#}% — النهاية المخططة {p.PlannedEndDate:yyyy/MM/dd}", now)));

                if (notes.Count > 0) await _notifications.AddRangeAsync(notes);
                sent += notes.Count;
                await _projects.MarkRemindersAsync(p.Id,
                    end != EndNotice.None ? now : null,   // إشعار الـ3 يغني عن الـ14 إن فات موعده
                    end == EndNotice.Last ? now : null,
                    progress80 ? now : null);
            }
            return sent;
        }

        private static Notification Note(int userId, int projectId, string title, string message, DateTime now) => new()
        {
            UserId = userId,
            Title = title,
            Message = message,
            Type = NotificationType.StudyProjectProgress,
            RelatedEntityType = "Study" + Domain.Enums.CentralStudiesBranch.StudyEntityType.Project,
            RelatedEntityId = projectId,
            CreatedAt = now
        };
    }
}
