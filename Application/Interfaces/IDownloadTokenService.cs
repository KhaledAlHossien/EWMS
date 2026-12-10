namespace Application.Interfaces
{
    /// <summary>
    /// روابط تنزيل قصيرة العمر (2026-12-10): تنزيل ملف كبير (مثل ZIP مخططات المشروع) يكون بالتنقل المباشر في المتصفح كي يُكتب إلى القرص
    /// بدل ذاكرة الصفحة، والتنقل لا يحمل ترويسة JWT. فيطلب المستخدم المصادَق رابطاً يحمل رمزاً موقّعاً ومشفّراً مقيّداً به وبجلسته
    /// وبغرض واحد وسجل واحد، صالحاً دقيقتين. إبطال الجلسة (خروج، تغيير دور…) يبطل روابطها.
    /// </summary>
    public interface IDownloadTokenService
    {
        /// <summary>مدة صلاحية الرابط</summary>
        TimeSpan Lifetime { get; }

        /// <summary>رمز للمستخدم الحالي وجلسته، لغرض وسجل محددين (extra = قيود إضافية مثل نوع المخطط)</summary>
        DownloadToken Issue(string purpose, int resourceId, string? extra = null);

        /// <summary>محتوى الرمز إن كان سليماً ولم ينتهِ، وجلسته قائمة وصاحبه فعّال؛ وإلا null</summary>
        Task<DownloadTicket?> ValidateAsync(string token, CancellationToken ct = default);
    }

    public sealed record DownloadToken(string Value, DateTime ExpiresAt);

    public sealed record DownloadTicket(int UserId, string SessionHash, string Purpose, int ResourceId, string? Extra);

    /// <summary>أغراض روابط التنزيل — رمز غرض لا يفتح غرضاً آخر</summary>
    public static class DownloadPurposes
    {
        public const string StudyDrawingsZip = "study-drawings-zip";
    }
}
