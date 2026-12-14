namespace Application.Interfaces.Common
{
    /// <summary>
    /// مخزن محتوى المرفقات (قرار المستخدم 2026-10-14). FileStorage:Mode = Database (الافتراضي: المحتوى في جداول …Contents كما كان)
    /// أو FileSystem (المحتوى في المجلد FileStorage:Root — مشاركة SMB يركّبها مدير الخادم كمسار عادي). السجل الذي له StorageKey
    /// يُقرأ من المجلد، والذي بلا مفتاح يُقرأ من القاعدة، فالملفات القديمة تبقى تعمل بعد التحويل.
    /// </summary>
    public interface IFileStore
    {
        /// <summary>
        /// يحفظ المحتوى في المجلد ويعيد مفتاحه، أو null في وضع Database (المستدعي يضعه في جدول المحتوى).
        /// يُستدعى قبل حفظ السجل: إن فشل الحفظ بعدها يبقى ملف يتيم يحذفه المنظّف الدوري.
        /// </summary>
        Task<string?> SaveAsync(string area, byte[] data, CancellationToken ct = default);

        /// <summary>يفتح ملفاً محفوظاً بمفتاحه للقراءة المتدفقة (KeyNotFoundException إن لم يوجد)</summary>
        Stream OpenRead(string key);

        /// <summary>
        /// كتابة متدفقة إلى المجلد **دائماً** أيّاً كان FileStorage:Mode (لملفات كبيرة بلا سقف، مثل مخططات فرع الدراسات):
        /// write يكتب المحتوى في ملف مؤقت داخل المجلد دون تحميله في الذاكرة، ثم يُفحص (OpenRead) ويُعتمد (CommitAsync)،
        /// وإن لم يُعتمد يُحذف عند التخلص منه. يتطلب FileStorage:Root (وإن لم يُضبط فمجلد wwwroot/upload في مجلد مشروع الـ API).
        /// <paramref name="folder"/>: مجلد فرعي للملف داخل المنطقة (مثل <c>projects/12</c> = مجلد المشروع 12)، وبلا مجلد يكون «سنة/شهر».
        /// </summary>
        Task<IStagedFile> StageAsync(string area, string? folder, Func<Stream, CancellationToken, Task> write, CancellationToken ct = default);
    }
}
