namespace Application.Common
{
    /// <summary>
    /// أقل تاريخ يقبله التطبيق: 2024-12-08 (طلب الواجهة 2026-12-20 — كل حقول التاريخ فيها لا تقبل ما قبله).
    /// يُفحص مركزياً على كل ما يصل إلى المتحكمات (API/Filters/MinimumDateFilter)، وهنا لما يصل نصاً
    /// (حقل تاريخ في طبقة خريطة، فلتر تقرير، ملف استيراد). مرآته في الواجهة.
    /// </summary>
    public static class DateRules
    {
        public static readonly DateTime MinDate = new(2024, 12, 8);

        public const string MinDateText = "2024/12/08";

        public static bool IsTooEarly(DateTime value) => value != default && value.Date < MinDate;

        public static bool IsTooEarly(DateOnly value) => value != default && value < DateOnly.FromDateTime(MinDate);

        public static string TooEarly(string? label = null) =>
            label == null ? $"لا يُقبل تاريخ قبل {MinDateText}" : $"«{label}»: لا يُقبل تاريخ قبل {MinDateText}";
    }
}
