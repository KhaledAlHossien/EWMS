using System.Globalization;

namespace Application.Interfaces.Reports
{
    /// <summary>قيم الفلاتر بعد التحقق منها (الخيارات ضمن الحدود، التواريخ صحيحة)</summary>
    public sealed class ReportFilterValues
    {
        private readonly IReadOnlyDictionary<string, string> _values;
        public ReportFilterValues(IReadOnlyDictionary<string, string> values) => _values = values;

        public string? Text(string key) => _values.TryGetValue(key, out var v) ? v : null;
        public int? Int(string key) => int.TryParse(Text(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : null;
        public DateTime? Date(string key) =>
            DateTime.TryParseExact(Text(key), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;
        /// <summary>نهاية يوم «إلى تاريخ» (لمقارنة تواريخ فيها وقت)</summary>
        public DateTime? EndOfDay(string key) => Date(key)?.AddDays(1).AddTicks(-1);
    }
}
