using Application.Common;
using Application.Interfaces.Identity;
using Infrastructure.Persistence.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace API.Hubs
{
    /// <summary>
    /// القناة اللحظية (اتصال واحد لكل تبويب). الاتصال يتطلب JWT صالحاً (يُمرَّر كـ access_token في الـ query).
    /// مفتوحة لكل مستخدم مسجّل (قرار المستخدم 2026-12-06: التحديث الفوري للجميع)، وتحمل شيئين:
    /// - الإشعارات: لمجموعة «notify:{userId}» فقط، ولا يدخلها إلا من يملك ViewNotifications عند الاتصال
    ///   (فمن لا يملكها لا يصله إشعار كما كان حين كانت القناة كلها مقيّدة بها).
    /// - «تغيّرت البيانات»: لمجموعات المجالات «topic:{topic}» التي يشترك بها التبويب عبر Watch حسب صفحته الحالية.
    /// </summary>
    [Authorize]
    public class NotificationHub : Hub
    {
        public const string Path = "/hubs/notifications";
        public const string ReceiveMethod = "notification";
        /// <summary>«تغيّرت البيانات» { topics, keys, origin } — الصفحات المفتوحة تعيد تحميل ما يخصّها (SignalRDataChangePublisher)</summary>
        public const string ChangedMethod = "changed";

        public static string NotifyGroup(int userId) => $"notify:{userId}";
        public static string TopicGroup(string topic) => $"topic:{topic}";

        /// <summary>مفتاح المجالات المشترك بها في Context.Items (تبقى طوال عمر الاتصال)</summary>
        private const string WatchedKey = "watched-topics";

        private readonly LiveSessions _sessions;
        private readonly IUserPermissionService _permissions;

        public NotificationHub(LiveSessions sessions, IUserPermissionService permissions)
        {
            _sessions = sessions;
            _permissions = permissions;
        }

        public override async Task OnConnectedAsync()
        {
            _sessions.Add(Context);
            if (int.TryParse(Context.UserIdentifier, out var userId)
                && await _permissions.HasAsync(userId, AppPermissions.ViewNotifications))
                await Groups.AddToGroupAsync(Context.ConnectionId, NotifyGroup(userId));
            await base.OnConnectedAsync();
        }

        public override Task OnDisconnectedAsync(Exception? exception)
        {
            _sessions.Remove(Context.ConnectionId);
            return base.OnDisconnectedAsync(exception);
        }

        /// <summary>
        /// المجالات التي تعرضها صفحات هذا التبويب الآن (القائمة كاملة تستبدل السابقة). أسماء غير معروفة تُهمل.
        /// المجموعة لا تكشف شيئاً: البث فيها أسماء مجالات ومفاتيح سجلات فقط، والقراءة من الـ API بصلاحيات صاحبها.
        /// </summary>
        public async Task Watch(string[]? topics)
        {
            var wanted = (topics ?? []).Where(DataChangeTopics.All.Contains).ToHashSet();
            var current = Context.Items.TryGetValue(WatchedKey, out var value) && value is HashSet<string> set ? set : [];
            foreach (var topic in current.Except(wanted)) await Groups.RemoveFromGroupAsync(Context.ConnectionId, TopicGroup(topic));
            foreach (var topic in wanted.Except(current)) await Groups.AddToGroupAsync(Context.ConnectionId, TopicGroup(topic));
            Context.Items[WatchedKey] = wanted;
        }
    }
}
