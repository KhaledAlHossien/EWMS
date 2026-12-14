namespace Application.Interfaces.Common
{
    /// <summary>ملف مكتوب في المجلد ولم يُعتمد بعد: يُقرأ للفحص ثم يُعتمد باسمه النهائي، أو يُحذف بالتخلص منه</summary>
    public interface IStagedFile : IAsyncDisposable
    {
        /// <summary>مفتاحه بعد الاعتماد (يُحفظ في السجل)</summary>
        string Key { get; }
        long Size { get; }
        /// <summary>قراءة قابلة للتنقّل من الملف المؤقت (لكشف نوعه من محتواه)</summary>
        Stream OpenRead();
        /// <summary>يجعله الملف النهائي — بعدها لا يُحذف بالتخلص منه</summary>
        Task CommitAsync();
        /// <summary>
        /// يحذف الملف حتى بعد اعتماده: يُستدعى إن فشل حفظ السجل الذي يشير إليه، فلا يبقى ملف بلا سجل
        /// (الترتيب: اعتماد الملف ثم حفظ السجل، وعند فشل الحفظ RevertAsync).
        /// </summary>
        Task RevertAsync();
    }
}
