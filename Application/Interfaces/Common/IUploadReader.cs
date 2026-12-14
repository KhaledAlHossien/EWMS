namespace Application.Interfaces.Common
{
    /// <summary>مصدر ملف مرفوع يُقرأ تدفقاً (يوفّره الـ controller من جسم الطلب) — لا يُحمَّل الملف في الذاكرة</summary>
    public interface IUploadReader
    {
        /// <summary>يكتب أول ملف في الطلب إلى الوجهة ويعيد اسمه الأصلي، أو null إن لم يُرسل ملف</summary>
        Task<string?> CopyFileToAsync(Stream destination, CancellationToken ct);
    }
}
