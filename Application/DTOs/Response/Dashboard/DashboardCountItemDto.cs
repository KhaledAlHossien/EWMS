namespace Application.DTOs.Response.Dashboard
{
    // ════════════════════════════════════════════════════════════════════
    // لوحات المتابعة = إحصائيات عامة للمؤسسة (الهيكل، الكادر، النشاط).
    // إحصائيات الإجازات لها صفحة مستقلة للرؤساء (VacationStatsDto) — قرار المستخدم 2026-09-28:
    // التطبيق منصة عامة لمؤسسة متعددة الفروع والمهام، والإجازات ميزة واحدة منه.
    // ════════════════════════════════════════════════════════════════════

    /// <summary>عنصر إحصائي بعدد (مثل الموظفين حسب الدور، الإجازات حسب النوع)</summary>
    public class DashboardCountItemDto
    {
        public string Label { get; set; } = string.Empty;
        public int Count { get; set; }
        public int Days { get; set; }
    }
}
