using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Application.DTOs.Response.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision
{
    /// <summary>
    /// حدود بند واحد وقراءة أرقامه من Excel، مشتركة بين جدول الكميات وبنود العقد. الحدود أصغر من دقة الأعمدة عمداً،
    /// فلا يفيض ضرب الكمية بالسعر.
    /// </summary>
    public static partial class SupervisionItemRules
    {
        public const int MaxItems = 5000;
        public const int QuantityDecimals = 3;
        public const int PriceDecimals = 2;
        public const decimal MaxQuantity = 999_999_999m;
        public const decimal MaxUnitPrice = 999_999_999_999m;
        /// <summary>قيمة عقد أو كفالة</summary>
        public const decimal MaxAmount = 999_999_999_999_999m;

        /// <summary>
        /// رقم مكتوب نصاً: أرقام لاتينية أو عربية، وفاصلة آلاف (1,234.5 أو ١٬٢٣٤٫٥). «12,5» لا يُعرف أهي 12.5 أم 125 فلا يُقبل.
        /// </summary>
        public static bool TryNumber(string? text, out decimal value)
        {
            var latin = new StringBuilder();
            foreach (var c in (text ?? string.Empty).Trim())
            {
                if (c is >= '\u0660' and <= '\u0669') latin.Append((char)('0' + c - '\u0660'));        // ٠–٩
                else if (c is >= '\u06F0' and <= '\u06F9') latin.Append((char)('0' + c - '\u06F0'));   // ۰–۹
                else if (c == '\u066B') latin.Append('.');                                             // ٫
                else if (c == '\u066C') latin.Append(',');                                             // ٬
                else if (c is not ('\u200E' or '\u200F')) latin.Append(c);
            }
            var number = latin.ToString();
            value = 0;
            if (number.Contains(','))
            {
                if (!Grouped().IsMatch(number)) return false;
                number = number.Replace(",", string.Empty);
            }
            return decimal.TryParse(number, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value);
        }

        [GeneratedRegex(@"^-?[0-9]{1,3}(,[0-9]{3})+(\.[0-9]+)?$")]
        private static partial Regex Grouped();

        /// <summary>كمية تقبلها أعمدة الكميات (فارغة، أو غير سالبة بثلاث منازل)</summary>
        public static bool IsQuantity(decimal? value) =>
            value is null || (value is >= 0 and <= MaxQuantity && decimal.Round(value.Value, QuantityDecimals) == value);

        /// <summary>سعر إفرادي تقبله أعمدة الأسعار (فارغ، أو غير سالب بمنزلتين)</summary>
        public static bool IsPrice(decimal? value) =>
            value is null || (value is >= 0 and <= MaxUnitPrice && decimal.Round(value.Value, PriceDecimals) == value);

        /// <summary>كمية سطر من الملف مقرّبة إلى دقة العمود (مع تنبيه إن تغيّرت)</summary>
        public static decimal ReadQuantity(string text, List<string> errors, List<string> warnings)
        {
            if (TryNumber(text, out var value)) return Rounded(value, QuantityDecimals, "الكمية", warnings);
            errors.Add(string.IsNullOrWhiteSpace(text) ? "الكمية مطلوبة" : $"الكمية «{Short(text, 30)}» غير مفهومة — اكتب رقماً مثل 1234.5");
            return 0;
        }

        /// <summary>كمية قد تُترك فارغة (null)، باسم عمودها في الرسائل</summary>
        public static decimal? ReadOptionalQuantity(string text, string label, List<string> errors, List<string> warnings)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            if (TryNumber(text, out var value)) return Rounded(value, QuantityDecimals, label, warnings);
            errors.Add($"{label} «{Short(text, 30)}» غير مفهومة — اكتب رقماً مثل 1234.5");
            return null;
        }

        /// <summary>السعر الإفرادي (فارغ = بلا سعر)</summary>
        public static decimal? ReadPrice(string text, List<string> errors, List<string> warnings)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            if (TryNumber(text, out var value)) return Rounded(value, PriceDecimals, "السعر", warnings);
            errors.Add($"السعر «{Short(text, 30)}» غير مفهوم — اكتب رقماً مثل 1234.5");
            return null;
        }

        private static decimal Rounded(decimal value, int decimals, string field, List<string> warnings)
        {
            var rounded = Math.Round(value, decimals, MidpointRounding.AwayFromZero);
            if (rounded != value) warnings.Add($"{field}: قُرّب الرقم إلى {rounded.ToString(CultureInfo.InvariantCulture)}");
            return rounded;
        }

        public static string Short(string text, int max) => text.Length <= max ? text : text[..(max - 1)] + "…";

        /// <summary>الحفظ يقبل الملف كاملاً أو لا شيء: سطر واحد فيه خطأ يوقفه</summary>
        public static void EnsureNoBadRows(SupervisionItemsImportReportDto report)
        {
            var bad = report.Rows.Where(r => !r.Ok).Select(r => r.Row).ToList();
            if (bad.Count > 0)
                throw new InvalidOperationException($"لم يُحفظ شيء: في الملف أخطاء ({RowsText(bad)}) — راجع المعاينة وصحّحها ثم أعد الاستيراد");
        }

        /// <summary>«السطر 5» أو «الأسطر 5، 9، 12 و4 غيرها» — رسالة رفض الملف</summary>
        public static string RowsText(IReadOnlyCollection<int> rows)
        {
            const int shown = 8;
            var list = string.Join("، ", rows.Take(shown));
            return rows.Count == 1 ? $"السطر {list}" : $"الأسطر {list}{(rows.Count > shown ? $" و{rows.Count - shown} غيرها" : string.Empty)}";
        }
    }
}
