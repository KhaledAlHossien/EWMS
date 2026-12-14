namespace Application.DTOs.Response.Reports
{
    /// <summary>أنواع أعمدة التقرير — تحدد التنسيق في Excel والطباعة والمعاينة</summary>
    public static class ReportColumnType
    {
        public const string Text = "text";
        public const string Number = "number";     // عدد صحيح
        public const string Decimal = "decimal";   // كمية/مدة بكسور
        public const string Money = "money";       // ل.س
        public const string Date = "date";
        public const string DateTime = "datetime";
    }
}
