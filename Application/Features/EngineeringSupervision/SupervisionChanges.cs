using System.Globalization;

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

        public static string Number(decimal? value) => value?.ToString("#,##0.######", CultureInfo.InvariantCulture) ?? string.Empty;

        private static string Show(string? value) => string.IsNullOrEmpty(value) ? "(فارغ)" : value;
    }
}
