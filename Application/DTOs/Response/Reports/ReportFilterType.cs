namespace Application.DTOs.Response.Reports
{
    /// <summary>أنواع فلاتر التقرير</summary>
    public static class ReportFilterType
    {
        public const string Date = "date";       // yyyy-MM-dd
        public const string Select = "select";   // قيمة من Options (الخيارات ضمن حدود المستخدم)
        public const string Text = "text";
        public const string Number = "number";   // عدد صحيح موجب
    }
}
