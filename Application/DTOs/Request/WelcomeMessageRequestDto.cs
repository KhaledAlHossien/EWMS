namespace Application.DTOs.Request
{
    /// <summary>إضافة رسالة ترحيبية أو تعديلها (إعدادات النظام) — «{الاسم}» داخل النص يُستبدل باسم المستخدم عند الدخول</summary>
    public class WelcomeMessageRequestDto
    {
        public string? Title { get; set; }
        public string Message { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }
}
