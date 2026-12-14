using Application.Interfaces.Common;
using Microsoft.AspNetCore.SignalR;

namespace API.Hubs
{
    /// <summary>
    /// البث اللحظي «تغيّرت البيانات» عبر القناة اللحظية نفسها (اتصال واحد لكل تبويب)، لمجموعات المجالات المتغيّرة فقط:
    /// تبويب لا يعرض شيئاً من هذه المجالات لا يصله شيء (اشترك بما يعرضه عبر NotificationHub.Watch).
    /// الحمولة أسماء المجالات ومفاتيح السجلات «Type:Id» — لا بيانات — فلا يصل أحداً شيء خارج صلاحياته: الصفحة تعيد القراءة من الـ API.
    /// تبويب مشترك بمجالين متغيّرين قد تصله الرسالة مرتين، والواجهة تجمعهما في تحميل واحد.
    /// </summary>
    public class SignalRDataChangePublisher : IDataChangePublisher
    {
        private readonly IHubContext<NotificationHub> _hub;

        public SignalRDataChangePublisher(IHubContext<NotificationHub> hub) => _hub = hub;

        public Task PublishAsync(DataChange change) =>
            _hub.Clients.Groups(change.Topics.Select(NotificationHub.TopicGroup).ToList())
                .SendAsync(NotificationHub.ChangedMethod, new { topics = change.Topics, keys = change.Keys, origin = change.Origin });
    }
}
