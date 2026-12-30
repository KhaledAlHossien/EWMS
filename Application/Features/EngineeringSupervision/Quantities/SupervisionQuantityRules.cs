using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Quantities
{
    /// <summary>
    /// حساب المنفَّذ من بنود العقد. المحاضر تُطبَّق بترتيب نهاية فترتها: التراكمي يحدد إجمالي البند، وغيره يُضاف إلى ما قبله،
    /// وبند لم يذكره المحضر يبقى على حاله. النسبة لا يرفعها تجاوز بند كميته (كل بند حتى كمية العقد)، والقيمة تحسبه.
    /// </summary>
    public static class SupervisionQuantityRules
    {
        /// <summary>دليل قسم التعاقد: عند 80% من الكميات يُنظر في أمر زيادة أو استلام نهائي</summary>
        public const decimal ConsumedAlertPercent = 80m;

        /// <summary>المعتمد قياس فريق المساحة (الحصر الفعلي)، وإلا فريق الإشراف، وإلا فريق التنفيذ؛ وما كتبه المقاول وحده لا يُحسب</summary>
        public static decimal? Measured(decimal? execution, decimal? supervision, decimal? survey) => survey ?? supervision ?? execution;

        /// <summary>يضيف محضراً إلى المتراكم</summary>
        public static void Add(Dictionary<int, decimal> totals, bool cumulative, IEnumerable<(int ItemId, decimal? Measured)> lines)
        {
            foreach (var (itemId, measured) in lines)
                if (measured is decimal quantity) totals[itemId] = cumulative ? quantity : totals.GetValueOrDefault(itemId) + quantity;
        }

        /// <summary>المتراكم بعد كل المحاضر، أو بعد ما يسبق محضراً (<paramref name="before"/>: نهاية فترته ورقمه) وحده</summary>
        public static Dictionary<int, decimal> Totals(IEnumerable<SupervisionMeasuredRow> rows, (DateTime PeriodTo, int ReportId)? before = null)
        {
            var totals = new Dictionary<int, decimal>();
            foreach (var report in rows.GroupBy(r => r.ReportId).OrderBy(g => g.First().PeriodTo).ThenBy(g => g.Key))
            {
                var first = report.First();
                if (before is var (periodTo, reportId) && (report.Key == reportId || !IsBefore((first.PeriodTo, report.Key), (periodTo, reportId)))) continue;
                Add(totals, first.IsCumulative, report.Select(r => (r.ContractItemId, Measured(r.ExecutionQuantity, r.SupervisionQuantity, r.SurveyQuantity))));
            }
            return totals;
        }

        /// <summary>المتراكم حتى محضر بعينه، وهو منه: الكمية المعتمدة في مطابقة الكشوف</summary>
        public static Dictionary<int, decimal> TotalsThrough(IEnumerable<SupervisionMeasuredRow> rows, DateTime periodTo, int reportId) =>
            Totals(rows.Where(r => r.ReportId == reportId || IsBefore((r.PeriodTo, r.ReportId), (periodTo, reportId))));

        private static bool IsBefore((DateTime PeriodTo, int ReportId) report, (DateTime PeriodTo, int ReportId) other) =>
            report.PeriodTo < other.PeriodTo || (report.PeriodTo == other.PeriodTo && report.ReportId < other.ReportId);

        /// <summary>النسبة والقيمة من المتراكم وأسعار العقد؛ null = لا شيء مقيس أو عقد بلا بنود مسعّرة</summary>
        public static (decimal? Percent, decimal? Value) Progress(IReadOnlyDictionary<int, decimal> totals, IReadOnlyCollection<SupervisionContractItemDto> items)
        {
            var contracted = items.Sum(i => i.CurrentQuantity * i.UnitPrice);
            if (totals.Count == 0 || contracted <= 0) return (null, null);
            var counted = items.Sum(i => Math.Min(totals.GetValueOrDefault(i.Id), i.CurrentQuantity) * i.UnitPrice);
            var value = items.Sum(i => SupervisionRules.LineTotal(totals.GetValueOrDefault(i.Id), i.UnitPrice));
            return (Math.Round(counted / contracted * 100m, 2, MidpointRounding.AwayFromZero), value);
        }

        /// <summary>
        /// يعيد حساب النسبة والقيمة المتراكمتين المحفوظتين في محاضر العقد المؤرشفة (أرشفة محضر أقدم أو إعادته تغيّر ما بعده).
        /// محضر بلا كميات مقيسة لا قياس له، ويبقى المعمول به قياس ما قبله.
        /// </summary>
        public static void Recalculate(IEnumerable<SupervisionQuantityReport> reports, IReadOnlyCollection<SupervisionContractItemDto> items)
        {
            var totals = new Dictionary<int, decimal>();
            foreach (var report in reports.OrderBy(r => r.PeriodTo).ThenBy(r => r.DocumentId))
            {
                var lines = report.Lines.Select(l => (l.ContractItemId, Measured: Measured(l.ExecutionQuantity, l.SupervisionQuantity, l.SurveyQuantity))).ToList();
                Add(totals, report.IsCumulative, lines);
                (report.MeasuredPercent, report.ExecutedValue) = lines.Any(l => l.Measured != null) ? Progress(totals, items) : (null, null);
                if (report.ExecutedValue > SupervisionItemRules.MaxAmount)
                    throw new InvalidOperationException("قيمة المنفَّذ أكبر من الحد المسموح — راجع الكميات المكتوبة في المحضر");
            }
        }

        /// <summary>
        /// المستهلك من كميات العقد بعد محاضره المؤرشفة: من قيمة المنفَّذ بلا سقف، وإلا النسبة المكتوبة في آخر محضر
        /// (عقد بقيمة إجمالية بلا بنود)
        /// </summary>
        public static decimal? Consumed(IEnumerable<SupervisionQuantityReport> reports, IReadOnlyCollection<SupervisionContractItemDto> items)
        {
            var latest = reports.OrderByDescending(r => r.PeriodTo).ThenByDescending(r => r.DocumentId).ToList();
            var contracted = items.Sum(i => SupervisionRules.LineTotal(i.CurrentQuantity, i.UnitPrice));
            if (contracted > 0 && latest.FirstOrDefault(r => r.ExecutedValue != null)?.ExecutedValue is decimal value) return value / contracted * 100m;
            return latest.FirstOrDefault(r => r.ProgressPercent != null)?.ProgressPercent;
        }
    }
}
