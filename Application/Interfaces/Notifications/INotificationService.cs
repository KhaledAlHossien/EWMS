using Domain.Entities.Notifications;

namespace Application.Interfaces.Notifications
{
    public interface INotificationService
    {
        Task AddAsync(Notification notification);
        Task AddRangeAsync(IEnumerable<Notification> notifications);

        Task<Notification?> GetByIdAsync(int id);
        Task<List<Notification>> GetByUserIdAsync(int userId, bool unreadOnly = false);
        /// <summary>صفحة من إشعارات مستخدم (الأحدث أولاً) مع العدد الكلي</summary>
        Task<(List<Notification> Items, int Total)> GetPageByUserIdAsync(int userId, bool unreadOnly, int page, int pageSize);
        Task<int> GetUnreadCountAsync(int userId);
        /// <summary>من وصله إشعار من هذا النوع عن هذا السجل (لئلا يُكرَّر)</summary>
        Task<HashSet<int>> GetRecipientsAsync(Domain.Enums.Notifications.NotificationType type, string relatedEntityType, int relatedEntityId);

        Task<bool> MarkAsReadAsync(Notification notification);
        Task<bool> MarkAllAsReadAsync(int userId);

        Task<bool> SaveChangesAsync();
    }
}
