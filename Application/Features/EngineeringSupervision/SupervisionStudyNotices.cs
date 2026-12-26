using Application.Interfaces.EngineeringSupervision;
using Application.Interfaces.Identity;
using Application.Interfaces.Notifications;
using Domain.Entities.CentralStudiesBranch;
using Domain.Entities.Notifications;
using Domain.Enums.Notifications;

namespace Application.Features.EngineeringSupervision
{
    /// <summary>
    /// الوصل بين الدراسات والإشراف: دراسة سُلّمت (أو اكتمل إصدارها التالي) تُعلن جاهزة للتنفيذ لمن يفتح مشاريع الإشراف؛
    /// وإن كان لها مشروع إشراف أُعلم متابعه بتغيّر إصدارها. تستدعيه معالجات الدراسات والعامل الخلفي.
    /// </summary>
    public sealed class SupervisionStudyNotices
    {
        /// <summary>الاستدراك لدراسات سُلّمت خلال هذه المدة فقط؛ الأقدم في قائمة «جاهز للتنفيذ»</summary>
        public const int CatchUpDays = 30;

        private readonly ISupervisionProjectService _projects;
        private readonly ISupervisionStudyService _studies;
        private readonly IUserPermissionService _permissions;
        private readonly INotificationService _notifications;
        private readonly SupervisionKit _kit;

        public SupervisionStudyNotices(ISupervisionProjectService projects, ISupervisionStudyService studies, IUserPermissionService permissions,
            INotificationService notifications, SupervisionKit kit)
        {
            _projects = projects;
            _studies = studies;
            _permissions = permissions;
            _notifications = notifications;
            _kit = kit;
        }

        /// <summary>اكتملت الدراسة: V1 بتأكيد التسليم، وما بعده بتوقيع رئيس الفرع على اعتماد الجودة</summary>
        public async Task DeliveredAsync(StudyProject study)
        {
            var now = DateTime.Now;
            var label = $"{study.Code} — {study.Name}";
            if (await _projects.GetByStudyAsync(study.Id) is { } opened)
            {
                await _kit.NotifyAsync(
                    await _kit.FollowerOrHoldersAsync(opened.FollowerUserId, opened.BranchId, SupervisionPermissions.EditProject),
                    NotificationType.SupervisionStudyReady, "اكتمل إصدار جديد من دراسة مشروع",
                    $"اكتمل الإصدار V{study.Version} من دراسة المشروع {label} (فُتح مشروع الإشراف على V{opened.StudyVersion}) — راجع ملف الدراسة، واستورد جدول الكميات من جديد إن تغيّر",
                    opened.Id, now);
                return;
            }
            var holders = await _permissions.GetUsersWithPermissionAsync(SupervisionPermissions.CreateProject);
            await SendReadyAsync(holders.Select(u => u.Id), study.Id, label, study.Version, now);
        }

        /// <summary>أُعيد فتح دراسة لها مشروع إشراف كإصدار جديد: لمتابعه (بلا مشروع إشراف تخرج من «جاهز للتنفيذ» حتى يكتمل الإصدار)</summary>
        public async Task ReopenedAsync(StudyProject study, string reason)
        {
            if (await _projects.GetByStudyAsync(study.Id) is not { } opened) return;
            await _kit.NotifyAsync(
                await _kit.FollowerOrHoldersAsync(opened.FollowerUserId, opened.BranchId, SupervisionPermissions.EditProject),
                NotificationType.SupervisionStudyReady, "أُعيد فتح دراسة مشروع قيد التنفيذ",
                $"أعاد فرع الدراسات فتح دراسة المشروع {study.Code} — {study.Name} كإصدار V{study.Version}: {reason} — يصلك إشعار عند اكتماله",
                opened.Id, DateTime.Now);
        }

        /// <summary>
        /// من صار يفتح مشاريع الإشراف بعد تسليم الدراسة (مُنح الصلاحية لاحقاً) يصله إشعارها مرة واحدة. ليس تذكيراً متكرراً.
        /// </summary>
        public async Task<int> CatchUpAsync(DateTime now)
        {
            var holders = (await _permissions.GetUsersWithPermissionAsync(SupervisionPermissions.CreateProject)).Select(u => u.Id).Distinct().ToList();
            if (holders.Count == 0) return 0;
            var (ready, _) = await _studies.SearchReadyAsync(new(), 1, SupervisionRules.MaxPageSize);
            var sent = 0;
            foreach (var study in ready.Where(s => s.DeliveredAt is DateTime at && at >= now.AddDays(-CatchUpDays) && at <= now.AddMinutes(-5)))
            {
                var already = await _notifications.GetRecipientsAsync(NotificationType.SupervisionStudyReady, SupervisionKit.ReadyNotice, study.StudyProjectId);
                sent += await SendReadyAsync(holders.Where(id => !already.Contains(id)), study.StudyProjectId, $"{study.Code} — {study.Name}", study.Version, now);
            }
            return sent;
        }

        private async Task<int> SendReadyAsync(IEnumerable<int> recipients, int studyProjectId, string label, int version, DateTime now)
        {
            var notes = recipients.Distinct().Select(id => new Notification
            {
                UserId = id,
                Title = "دراسة جاهزة للتنفيذ",
                Message = $"سُلّمت دراسة المشروع {label}{(version > 1 ? $" (V{version})" : string.Empty)} — يُفتح مشروع الإشراف عند وصول أمر التنفيذ",
                Type = NotificationType.SupervisionStudyReady,
                RelatedEntityType = SupervisionKit.ReadyNotice,
                RelatedEntityId = studyProjectId,
                CreatedAt = now
            }).ToList();
            if (notes.Count > 0) await _notifications.AddRangeAsync(notes);
            return notes.Count;
        }
    }
}
