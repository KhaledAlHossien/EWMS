using System.Globalization;
using Domain.Entities.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision
{
    /// <summary>يجمع ما تغيّر فعلاً في تعديل سجل («الحقل: قديم ← جديد») لتفاصيل سجل النشاط</summary>
    public sealed class SupervisionChanges
    {
        private readonly List<string> _lines = [];

        public bool Any => _lines.Count > 0;

        /// <summary>null إن لم يتغيّر شيء</summary>
        public string? Text => _lines.Count == 0 ? null : string.Join("\n", _lines);

        public SupervisionChanges Add(string label, string? before, string? after)
        {
            if ((before ?? string.Empty) != (after ?? string.Empty)) _lines.Add($"{label}: {Show(before)} ← {Show(after)}");
            return this;
        }

        public SupervisionChanges Add(string label, DateTime? before, DateTime? after) =>
            Add(label, before?.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture), after?.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture));

        public SupervisionChanges Add(string label, decimal? before, decimal? after) =>
            before == after ? this : Add(label, Number(before), Number(after));

        public SupervisionChanges Add(string label, int? before, int? after) =>
            before == after ? this : Add(label, before?.ToString(CultureInfo.InvariantCulture), after?.ToString(CultureInfo.InvariantCulture));

        /// <summary>نص طويل: يُذكر أنه تغيّر دون محتواه</summary>
        public SupervisionChanges AddLong(string label, string? before, string? after)
        {
            if ((before ?? string.Empty) != (after ?? string.Empty)) _lines.Add($"{label}: تغيّر");
            return this;
        }

        /// <summary>قائمة صفوف بمفاتيحها: «البنود: أُضيف 3، عُدّل 2، حُذف 1»</summary>
        public SupervisionChanges AddRows<TKey, TValue>(string label, Dictionary<TKey, TValue> before, Dictionary<TKey, TValue> after) where TKey : notnull
        {
            var added = after.Keys.Count(k => !before.ContainsKey(k));
            var removed = before.Keys.Count(k => !after.ContainsKey(k));
            var edited = after.Count(x => before.TryGetValue(x.Key, out var old) && !EqualityComparer<TValue>.Default.Equals(old, x.Value));
            List<string> parts = [];
            if (added > 0) parts.Add($"أُضيف {added}");
            if (edited > 0) parts.Add($"عُدّل {edited}");
            if (removed > 0) parts.Add($"حُذف {removed}");
            if (parts.Count > 0) _lines.Add($"{label}: {string.Join("، ", parts)}");
            return this;
        }

        /// <summary>الشروط المالية والمدد: في العقد، وفي طلب التعاقد الذي يُنشأ منه</summary>
        public SupervisionChanges AddTerms(ISupervisionTerms before, ISupervisionTerms after) =>
            Add("الغرامة اليومية %", (decimal?)before.DailyPenaltyPercent, after.DailyPenaltyPercent)
            .Add("مضاعفة الغرامة كل (يوم)", before.PenaltyDoublesEveryDays, after.PenaltyDoublesEveryDays)
            .Add("سقف الغرامة %", (decimal?)before.PenaltyCapPercent, after.PenaltyCapPercent)
            .Add("أقصى تأخير (يوم)", before.MaxDelayDays, after.MaxDelayDays)
            .Add("التأمين النهائي %", (decimal?)before.FinalGuaranteePercent, after.FinalGuaranteePercent)
            .Add("المحتجز %", (decimal?)before.RetentionPercent, after.RetentionPercent)
            .Add("حد أوامر التغيير %", (decimal?)before.ChangeLimitPercent, after.ChangeLimitPercent)
            .Add("الضمان (شهر)", (int?)before.WarrantyMonths, after.WarrantyMonths);

        public static string Number(decimal? value) => value?.ToString("#,##0.######", CultureInfo.InvariantCulture) ?? string.Empty;

        private static string Show(string? value) => string.IsNullOrEmpty(value) ? "(فارغ)" : value;
    }
}
