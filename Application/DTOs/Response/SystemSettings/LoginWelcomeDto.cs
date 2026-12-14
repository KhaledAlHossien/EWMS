namespace Application.DTOs.Response.SystemSettings
{
    /// <summary>الرسالة المختارة عشوائياً مع ردّ تسجيل الدخول (null إن لم توجد رسالة مفعّلة) — شكلها لا يتغير</summary>
    public class LoginWelcomeDto
    {
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }
}
