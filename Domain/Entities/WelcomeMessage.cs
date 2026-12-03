namespace Domain.Entities
{
    /// <summary>
    /// رسالة ترحيبية (إعدادات النظام، قرار المستخدم 2026-12-03): يضيف المسؤول عدة رسائل، ومع كل تسجيل دخول
    /// تُختار واحدة عشوائياً من المفعّلة وتظهر للمستخدم كإشعار منبثق. لا تُحفظ في قائمة إشعاراته.
    /// للمؤسسة كلها (لا فرع لها)، و«{الاسم}» داخل النص يُستبدل باسم المستخدم.
    /// </summary>
    public class WelcomeMessage
    {
        public int Id { get; set; }
        /// <summary>عنوان قصير اختياري (الفارغ = «أهلاً بك»)</summary>
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        /// <summary>المعطّلة تبقى محفوظة ولا تُختار عند الدخول</summary>
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }      // UTC
        public DateTime? UpdatedAt { get; set; }     // UTC
    }
}
