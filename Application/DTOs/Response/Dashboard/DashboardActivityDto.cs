namespace Application.DTOs.Response.Dashboard
{
    /// <summary>
    /// "آخر الإجراءات" العامة في النطاق: انضمام الموظفين.
    /// لا يوجد سجل تدقيق منفصل — تُستنتج من تاريخ إنشاء الحساب.
    /// </summary>
    public class DashboardActivityDto
    {
        public string Type { get; set; } = string.Empty; // UserJoined
        public string Icon { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        public string Scope { get; set; } = string.Empty; // الفرع / القسم / المكتب المعني
        public DateTime Date { get; set; }
    }
}
