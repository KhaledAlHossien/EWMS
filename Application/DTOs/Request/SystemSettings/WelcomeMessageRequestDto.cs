using Domain.Enums.SystemSettings;

namespace Application.DTOs.Request.SystemSettings
{
    /// <summary>
    /// إضافة رسالة ترحيبية / رسالة دوام أو تعديلها (إعدادات النظام) — «{الاسم}» داخل النص يُستبدل باسم المستخدم.
    /// الحقول الجديدة (2026-12-05) اختيارية كي لا تنكسر الواجهة القديمة: عند الإضافة يُفترض Login / Greeting / كل الأيام / أي موسم،
    /// وعند التعديل يبقى ما لم يُرسَل على حاله.
    /// </summary>
    public class WelcomeMessageRequestDto
    {
        public string? Title { get; set; }
        public string Message { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;

        public WorkdayPeriod? Period { get; set; }
        public WelcomeMessageCategory? Category { get; set; }
        /// <summary>الأحد 1 … السبت 64؛ 0 = كل الأيام</summary>
        public int? DaysOfWeek { get; set; }
        public string? Source { get; set; }
        public MessageSeason? Season { get; set; }
    }
}
