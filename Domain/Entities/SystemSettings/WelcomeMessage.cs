using Domain.Enums.SystemSettings;

namespace Domain.Entities.SystemSettings
{
    /// <summary>
    /// رسالة ترحيبية / رسالة دوام (إعدادات النظام، قرار المستخدم 2026-12-03، ووُسّعت 2026-12-05 بطلب الواجهة):
    /// رسائل الفترة Login تُختار عشوائياً مع كل تسجيل دخول، والفترات الأخرى تعرضها الواجهة خلال يوم العمل
    /// (من GET WelcomeMessages/Today). لا تُحفظ في قائمة الإشعارات. للمؤسسة كلها، و«{الاسم}» يُستبدل باسم المستخدم.
    /// </summary>
    public class WelcomeMessage
    {
        public int Id { get; set; }
        /// <summary>عنوان قصير اختياري (الفارغ = «أهلاً بك»)</summary>
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        /// <summary>المعطّلة تبقى محفوظة ولا تُعرض</summary>
        public bool IsActive { get; set; }

        public WorkdayPeriod Period { get; set; }
        public WelcomeMessageCategory Category { get; set; }
        /// <summary>أيام الأسبوع (bitmask): الأحد 1، الإثنين 2، الثلاثاء 4، الأربعاء 8، الخميس 16، الجمعة 32، السبت 64؛ 0 = كل الأيام</summary>
        public int DaysOfWeek { get; set; }
        /// <summary>مصدر الذكر أو الحديث (اختياري)، مثل «رواه مسلم»</summary>
        public string? Source { get; set; }
        public MessageSeason Season { get; set; }
        /// <summary>من مكتبة النظام (مزروعة في الـ migration): تُعدَّل وتُعطَّل ولا تُحذف</summary>
        public bool IsSystem { get; set; }

        public DateTime CreatedAt { get; set; }      // UTC
        public DateTime? UpdatedAt { get; set; }     // UTC
    }
}
