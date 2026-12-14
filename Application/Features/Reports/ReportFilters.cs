using System.Globalization;
using Application.DTOs.Response.Reports;

namespace Application.Features.Reports
{
    /// <summary>بناء تعريفات الفلاتر (مشترك بين التقارير)</summary>
    public static class ReportFilters
    {
        public const string From = "from", To = "to";

        public static ReportFilterDto Date(string key, string label, DateTime? @default = null, bool required = false) => new()
        {
            Key = key,
            Label = label,
            Type = ReportFilterType.Date,
            Required = required,
            Default = @default?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        };

        /// <summary>«من تاريخ» و«إلى تاريخ» بقيم افتراضية</summary>
        public static IEnumerable<ReportFilterDto> Period(DateTime from, DateTime to) =>
            [Date(From, "من تاريخ", from), Date(To, "إلى تاريخ", to)];

        public static ReportFilterDto Select(string key, string label, IEnumerable<ReportOptionDto> options,
            string? dependsOn = null, bool required = false, string? @default = null, string? hint = null) => new()
            {
                Key = key,
                Label = label,
                Type = ReportFilterType.Select,
                Options = options.ToList(),
                DependsOn = dependsOn,
                Required = required,
                Default = @default,
                Hint = hint
            };

        public static ReportFilterDto Text(string key, string label, string? hint = null) => new()
        {
            Key = key,
            Label = label,
            Type = ReportFilterType.Text,
            Hint = hint
        };

        public static ReportFilterDto Number(string key, string label, string? hint = null) => new()
        {
            Key = key,
            Label = label,
            Type = ReportFilterType.Number,
            Hint = hint
        };

        public static IEnumerable<ReportOptionDto> YesOnly(string label = "نعم") => [new("1", label)];

        /// <summary>أول السنة الحالية</summary>
        public static DateTime YearStart => new(DateTime.Today.Year, 1, 1);
        public static DateTime YearEnd => new(DateTime.Today.Year, 12, 31);
        public static DateTime MonthStart => new(DateTime.Today.Year, DateTime.Today.Month, 1);
    }
}
