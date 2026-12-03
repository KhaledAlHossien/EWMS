namespace Application.DTOs.Response
{
    public class WelcomeMessageResponseDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }      // UTC
        public DateTime? UpdatedAt { get; set; }     // UTC
    }

    /// <summary>الرسالة المختارة عشوائياً مع ردّ تسجيل الدخول (null إن لم توجد رسالة مفعّلة)</summary>
    public class LoginWelcomeDto
    {
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }
}
