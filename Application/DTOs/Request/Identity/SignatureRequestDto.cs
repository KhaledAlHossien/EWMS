namespace Application.DTOs.Request.Identity
{
    /// <summary>صورة التوقيع كـ Data URL (PNG/JPEG)، أو فارغة لإيقاف التوقيع — مع كلمة مرور المستخدم للتأكيد</summary>
    public class SignatureRequestDto
    {
        public string? Image { get; set; }
        public string Password { get; set; } = string.Empty;
    }
}
