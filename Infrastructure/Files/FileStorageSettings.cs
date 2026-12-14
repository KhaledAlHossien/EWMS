using Microsoft.Extensions.Configuration;

namespace Infrastructure.Files
{
    /// <summary>إعدادات مخزن المرفقات (FileStorage:Mode و FileStorage:Root) — تُقرأ مرة عند الإقلاع</summary>
    public sealed class FileStorageSettings
    {
        public FileStorageSettings(IConfiguration configuration)
        {
            var mode = configuration["FileStorage:Mode"]?.Trim();
            UseFileSystem = string.Equals(mode, "FileSystem", StringComparison.OrdinalIgnoreCase);
            ModeValid = string.IsNullOrEmpty(mode) || UseFileSystem || string.Equals(mode, "Database", StringComparison.OrdinalIgnoreCase);
            var root = configuration["FileStorage:Root"]?.Trim();
            // بلا مجلد مضبوط: مجلد wwwroot/upload داخل مجلد مشروع الـ API (يضبطه Program.cs من مجلد المحتوى) — حلّ مؤقت للتطوير بقرار المستخدم
            if (string.IsNullOrEmpty(root))
            {
                root = configuration["FileStorage:DefaultRoot"]?.Trim();
                IsDefaultRoot = !string.IsNullOrEmpty(root);
            }
            Root = string.IsNullOrEmpty(root) ? null : Path.GetFullPath(root);
        }

        /// <summary>true = المجلد هو الافتراضي (wwwroot/upload داخل مشروع الـ API) لا مجلداً ضُبط صراحةً</summary>
        public bool IsDefaultRoot { get; }

        /// <summary>true = المرفقات الجديدة تُحفظ في المجلد؛ false = في القاعدة (الافتراضي)</summary>
        public bool UseFileSystem { get; }
        public bool ModeValid { get; }
        /// <summary>مسار المجلد (قد يُضبط في وضع Database أيضاً لقراءة ملفات حُفظت فيه قبل الرجوع إلى القاعدة)</summary>
        public string? Root { get; }

        /// <summary>مشكلة تمنع الإقلاع (للرسالة العربية في StartupSettings)، أو null</summary>
        public string? Problem()
        {
            // المجلد الافتراضي يُنشأ عند الإقلاع (فحص /health يكتب فيه ملف اختبار). تعذّر إنشائه (مجلد التطبيق للقراءة فقط مثلاً)
            // لا يوقف الإقلاع في وضع Database: بقية النظام لا تحتاجه، فيظهر /health «Degraded» ويفشل رفع مرفقات الدراسات برسالة واضحة.
            if (IsDefaultRoot && Root != null)
            {
                try { Directory.CreateDirectory(Root); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
                {
                    if (UseFileSystem) return $"تعذّر إنشاء مجلد المرفقات الافتراضي: {Root} — اضبط FileStorage__Root على مجلد يملك مستخدم الخدمة الكتابة فيه";
                }
            }
            if (!ModeValid) return "طريقة حفظ المرفقات (FileStorage__Mode): Database أو FileSystem";
            if (!UseFileSystem) return null;
            if (Root == null) return "مجلد المرفقات (FileStorage__Root): مطلوب عند FileStorage__Mode=FileSystem";
            if (!Directory.Exists(Root)) return $"مجلد المرفقات (FileStorage__Root) غير موجود: {Root} — هل رُكّبت المشاركة؟";
            if (!FileStore.CanWrite(Root)) return $"مجلد المرفقات (FileStorage__Root) لا يقبل الكتابة: {Root} — تحقق من صلاحيات مستخدم الخدمة على المشاركة";
            return null;
        }
    }
}
