using Application.Common;
using Application.Interfaces.EngineeringSupervision;
using Application.Interfaces.Identity;
using Application.Interfaces.Notifications;
using Domain.Entities.EngineeringSupervision;
using Domain.Entities.Identity;
using Domain.Entities.Notifications;
using Domain.Enums.EngineeringSupervision;
using Domain.Enums.Notifications;

namespace Application.Features.EngineeringSupervision
{
    /// <summary>
    /// أدوات مشتركة لمعالجات الإشراف (خدمة لكل طلب HTTP): المستخدم الحالي وصلاحياته، إعدادات فرعه، سجل النشاط، والإشعارات.
    /// </summary>
    public sealed class SupervisionKit
    {
        /// <summary>صفحة مشروع الإشراف في الواجهة</summary>
        public const string ProjectNotice = "SupervisionProject";
        /// <summary>قائمة «جاهز للتنفيذ» (المعرّف رقم مشروع الدراسات)</summary>
        public const string ReadyNotice = "SupervisionReadyStudies";
        /// <summary>صفحة العقد (مدته وكمياته وملاحظاته)</summary>
        public const string ContractNotice = "SupervisionContract";
        /// <summary>صفحة الزيارة (المعرّف رقم وثيقتها)</summary>
        public const string VisitNotice = "SupervisionVisit";
        /// <summary>صفحة الوثيقة بحسب نوعها (توقيع، قرار، عضوية لجنة)</summary>
        public const string DocumentNotice = "SupervisionDocument";
        /// <summary>صفحة عملية التعاقد (عروضها ومحاضرها وترسيتها)</summary>
        public const string TenderNotice = "SupervisionTender";

        private readonly IUserService _users;
        private readonly IUserPermissionService _permissions;
        private readonly ISupervisionActivityLogService _log;
        private readonly ISupervisionSettingsService _settings;
        private readonly INotificationService _notifications;
        private readonly Dictionary<int, SupervisionSettings> _settingsByBranch = [];
        private Viewer? _viewer;

        public SupervisionKit(IUserService users, IUserPermissionService permissions, ISupervisionActivityLogService log,
            ISupervisionSettingsService settings, INotificationService notifications)
        {
            _users = users;
            _permissions = permissions;
            _log = log;
            _settings = settings;
            _notifications = notifications;
        }

        public async Task<Viewer> ViewerAsync() => _viewer ??= await Viewer.CurrentAsync(_users, _permissions);

        /// <summary>إعدادات الفرع المحفوظة، أو الافتراضية إن لم تُحفظ بعد</summary>
        public async Task<SupervisionSettings> SettingsAsync(int branchId)
        {
            if (!_settingsByBranch.TryGetValue(branchId, out var settings))
                _settingsByBranch[branchId] = settings = await _settings.GetAsync(branchId) ?? SupervisionRules.DefaultSettings(branchId);
            return settings;
        }

        // ════════════════════ سجل النشاط ════════════════════

        /// <summary>حدث في مشروع (أو في عقد أو كفالة أو جدول كميات أو مرفق داخله)</summary>
        public Task LogAsync(SupervisionProject project, SupervisionEntityType type, int entityId, SupervisionLogAction action,
            string title, string? details = null) =>
            LogAsync(project.BranchId, project.Id, type, entityId, action, title, details);

        /// <summary>projectId فارغ: سجل مقاول أو إعداد أو قائمة</summary>
        public async Task LogAsync(int? branchId, int? projectId, SupervisionEntityType type, int entityId, SupervisionLogAction action,
            string title, string? details = null)
        {
            var viewer = await ViewerAsync();
            await _log.AddAsync(new SupervisionActivityLog
            {
                BranchId = branchId,
                ProjectId = projectId,
                EntityType = type,
                EntityId = entityId,
                Action = action,
                Title = title.Length > 200 ? title[..200] : title,
                Details = SupervisionRules.Clean(details),
                UserId = viewer.Id,
                CreatedAt = DateTime.Now
            });
        }

        // ════════════════════ الإشعارات ════════════════════

        /// <summary>
        /// من يُنبَّه عن مشروع: متابعه إن كان حسابه نشطاً، وإلا من يملك <paramref name="fallbackPermission"/> في فرعه
        /// </summary>
        public async Task<List<int>> FollowerOrHoldersAsync(int? followerUserId, int branchId, string fallbackPermission)
        {
            if (followerUserId is int id && await _users.GetByIdAsync(id) is { IsActive: true }) return [id];
            return (await HoldersAsync(branchId, fallbackPermission)).Select(u => u.Id).ToList();
        }

        /// <summary>من يملك إحدى الصلاحيات في الفرع وحسابه نشط (مدير النظام بلا فرع فليس منهم)</summary>
        public async Task<List<User>> HoldersAsync(int branchId, params string[] permissions)
        {
            Dictionary<int, User> holders = [];
            foreach (var permission in permissions)
                foreach (var user in await _permissions.GetUsersWithPermissionAsync(permission, branchId: branchId)) holders.TryAdd(user.Id, user);
            return [.. holders.Values];
        }

        /// <summary>من هؤلاء من يملك إحدى الصلاحيات في الفرع وحسابه نشط</summary>
        public async Task<List<int>> HoldersAmongAsync(IReadOnlyCollection<int> userIds, int branchId, params string[] permissions)
        {
            if (userIds.Count == 0) return [];
            var holders = (await HoldersAsync(branchId, permissions)).Select(u => u.Id).ToHashSet();
            return userIds.Where(holders.Contains).ToList();
        }

        /// <summary>إشعار يفتح صفحة مشروع الإشراف</summary>
        public Task<int> NotifyAsync(IEnumerable<int> recipients, NotificationType type, string title, string message, int projectId, DateTime now) =>
            NotifyAsync(recipients, type, title, message, ProjectNotice, projectId, now);

        public async Task<int> NotifyAsync(IEnumerable<int> recipients, NotificationType type, string title, string message,
            string entityType, int entityId, DateTime now)
        {
            var notes = recipients.Distinct().Select(id => new Notification
            {
                UserId = id,
                Title = title,
                Message = message,
                Type = type,
                RelatedEntityType = entityType,
                RelatedEntityId = entityId,
                CreatedAt = now
            }).ToList();
            if (notes.Count > 0) await _notifications.AddRangeAsync(notes);
            return notes.Count;
        }
    }
}
