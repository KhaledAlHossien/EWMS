using Application.DTOs.Response.Identity;

namespace Application.Interfaces.Identity
{
    /// <summary>نتيجة الدخول: Response عند النجاح، أو LockedUntil إن كان الحساب مقفلاً مؤقتاً، وإلا بيانات خاطئة</summary>
    public sealed record LoginOutcome(LoginResponse? Response, DateTime? LockedUntil)
    {
        public static readonly LoginOutcome Invalid = new(null, null);
    }
}
