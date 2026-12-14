using Domain.Entities.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Infrastructure.Persistence.Data
{
    /// <summary>
    /// مفاتيح «Type:Id» لسجل متغيّر في البث اللحظي: مفتاحه هو، ومفاتيح كل سجل يشير إليه مباشرة (FK)،
    /// وأسلافه في مجاله نفسه صعوداً عبر المفاتيح الأجنبية (مهمة ← مرحلة ← مشروع ← أمر مباشرة ← … ← طلب الدراسة)،
    /// فتعرف صفحة التفاصيل أن التغيير يخص سجلها مهما كان عمقه. Type = اسم الكيان الجذر (ProjectDrawing لا ArchitecturalDrawing).
    /// السلف غير المحمّل في المتتبّع يُقرأ بـ Find (مفتاح أساسي، غالباً محمّل أصلاً لأن المعالج قرأه للتحقق).
    /// </summary>
    internal static class DataChangeKeys
    {
        /// <summary>أقصى عمق صعود (سلسلة الدراسات أطولها: مهمة ← مرحلة ← مشروع ← أمر ← رد ← تكليف ← طلب)</summary>
        private const int MaxDepth = 8;

        public static string TypeName(IEntityType type) => type.GetRootType().ClrType.Name;

        public static string? OwnKey(EntityEntry entry)
        {
            var key = entry.Metadata.FindPrimaryKey();
            if (key is not { Properties.Count: 1 }) return null;
            var value = entry.Property(key.Properties[0].Name).CurrentValue;
            return value is null || (value is int i && i <= 0) ? null : $"{TypeName(entry.Metadata)}:{value}";
        }

        /// <summary>مفاتيح ما يشير إليه السجل وأسلافه في مجاله (قبل الحفظ: قيم المحذوف ما زالت متاحة)</summary>
        public static async ValueTask AddRelatedAsync(DbContext context, EntityEntry entry, string topic, ISet<string> keys,
            Func<Type, object, ValueTask<object?>> find)
        {
            var visited = new HashSet<string>();
            await WalkAsync(context, entry, topic, keys, visited, find, 0);
        }

        private static async ValueTask WalkAsync(DbContext context, EntityEntry entry, string topic, ISet<string> keys,
            HashSet<string> visited, Func<Type, object, ValueTask<object?>> find, int depth)
        {
            foreach (var fk in entry.Metadata.GetForeignKeys())
            {
                if (fk.Properties.Count != 1) continue;
                var principal = fk.PrincipalEntityType;
                // المستخدم يُشار إليه من كل جدول تقريباً (المنشئ، المسند إليه…): مفتاحه ضجيج لا يفيد أي صفحة
                if (principal.GetRootType().ClrType == typeof(User)) continue;

                var property = entry.Property(fk.Properties[0].Name);
                foreach (var value in Values(entry, property))
                {
                    var key = $"{TypeName(principal)}:{value}";
                    keys.Add(key);
                    // الصعود داخل المجال نفسه فقط، وعبر المفتاح الأساسي
                    if (depth >= MaxDepth || !fk.PrincipalKey.IsPrimaryKey() || !visited.Add(key)
                        || DataChangeTopics.Of(principal.ClrType) != topic) continue;
                    var parent = await find(principal.GetRootType().ClrType, value);
                    if (parent != null) await WalkAsync(context, context.Entry(parent), topic, keys, visited, find, depth + 1);
                }
            }
        }

        /// <summary>القيمة الحالية، والأصلية أيضاً إن تغيّرت (نقل مهمة من مرحلة إلى أخرى يخص الاثنتين)</summary>
        private static IEnumerable<object> Values(EntityEntry entry, PropertyEntry property)
        {
            var current = property.CurrentValue;
            if (current != null) yield return current;
            if (entry.State == EntityState.Modified && property.IsModified && property.OriginalValue is { } original && !Equals(original, current))
                yield return original;
        }
    }
}
