using Domain.Entities.Identity;
using Domain.Entities.Notifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Infrastructure.Persistence.Data
{
    /// <summary>
    /// مجال كل كيان في البث اللحظي «تغيّرت البيانات»: الواجهة تشترك بالمجالات لا بأسماء الكيانات
    /// (مرآتها في الواجهة: LiveTopic في core/services/live-reload.ts — أي مجال جديد يُضاف في الطرفين).
    /// كيان جديد يتبع مجاله تلقائياً بمجلد ميزته في Domain/Entities؛ مجلد ميزة جديد يُضاف إلى TopicByFeature.
    /// </summary>
    public static class DataChangeTopics
    {
        public const string Org = "org";
        public const string Vacations = "vacations";
        public const string Settings = "settings";
        public const string Devices = "devices";
        public const string Maintenance = "maintenance";
        public const string Map = "map";
        public const string Tasks = "tasks";
        public const string Todo = "todo";
        public const string Studies = "studies";
        public const string Supervision = "supervision";
        public const string Reports = "reports";

        /// <summary>كل المجالات (ما يقبله NotificationHub.Watch)</summary>
        public static readonly IReadOnlySet<string> All = new HashSet<string>
            { Org, Vacations, Settings, Devices, Maintenance, Map, Tasks, Todo, Studies, Supervision, Reports };

        /// <summary>تتغيّر مع كل دخول وخروج ولها قناتها الخاصة (الإشعارات) — لا تُبث</summary>
        private static readonly HashSet<Type> Ignored = [typeof(UserToken), typeof(Notification)];

        /// <summary>كيان مستثنى من البث عمداً (اختبار DataChangeTopicsTests: كل كيان إمّا له مجال أو هنا)</summary>
        public static bool IsIgnored(Type type) => Ignored.Contains(type);

        /// <summary>حقول المستخدم التي يغيّرها الدخول نفسه (عدّاد المحاولات والقفل) — تعديلها وحده ليس تغييراً في البيانات المعروضة</summary>
        private static readonly HashSet<string> UserLoginFields = [nameof(User.FailedLoginCount), nameof(User.LockoutUntil)];

        /// <summary>مجال السجل المتغيّر، أو null إن كان لا يُبث</summary>
        public static string? Of(EntityEntry entry)
        {
            var type = entry.Metadata.ClrType;
            if (Ignored.Contains(type)) return null;
            if (entry.State == EntityState.Modified && type == typeof(User)
                && entry.Properties.Where(p => p.IsModified).All(p => UserLoginFields.Contains(p.Metadata.Name)))
                return null;
            return Of(type);
        }

        /// <summary>مجلد الكيان في Domain/Entities (= آخر جزء من مساحة اسمه) ← مجاله</summary>
        private static readonly Dictionary<string, string> TopicByFeature = new()
        {
            ["Organization"] = Org,
            ["Identity"] = Org,
            ["Vacations"] = Vacations,
            ["SystemSettings"] = Settings,
            ["DeviceInventory"] = Devices,
            ["Maintenance"] = Maintenance,
            ["MapLayers"] = Map,
            ["AssignedTasks"] = Tasks,
            ["ToDoLists"] = Todo,
            ["CentralStudiesBranch"] = Studies,
            ["EngineeringSupervision"] = Supervision,
            ["Reports"] = Reports,
        };

        public static string? Of(Type type)
        {
            var ns = type.Namespace ?? "";
            var feature = ns[(ns.LastIndexOf('.') + 1)..];
            return TopicByFeature.GetValueOrDefault(feature);
        }
    }
}
