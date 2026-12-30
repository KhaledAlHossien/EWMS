using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.PriceMatches
{
    /// <summary>حساب مطابقة الكشوف: لكل بند الفرق بين كميته المعتمدة ميدانياً وكميته في الكشوف، وقيمته بسعر العقد</summary>
    public static class SupervisionPriceMatchRules
    {
        public const string NoLines = "المطابقة بلا بنود — أدخل كميات الكشوف أو استوردها من Excel";
        public const string NoReport = "لا تقرير كميات مؤرشف لهذا العقد — أرشف الحصر الفعلي أو محضر الحصر النهائي أولاً";
        public const string NoItems = "العقد بلا بنود — مطابقة الكشوف لعقد له بنود بأسعارها";

        /// <summary>ما يمنع إضافة مطابقة للعقد أياً كان ما يُكتب فيها (null = لا مانع)، بعد مرحلته</summary>
        public static string? CreateProblem(bool hasArchivedReport, bool hasItems) => !hasArchivedReport ? NoReport : hasItems ? null : NoItems;

        /// <summary>تقرير الكميات المعتمد إن لم يُختر غيره: آخر حصر فعلي مؤرشف، وإلا آخر محضر حصر</summary>
        /// <param name="archived">فترات محاضر العقد المؤرشفة من الأقدم</param>
        public static SupervisionReportPeriodRow Latest(List<SupervisionReportPeriodRow> archived) =>
            archived.LastOrDefault(r => r.Kind == SupervisionDocumentKind.QuantitySurvey) ?? archived[^1];

        /// <summary>كميات الكشوف من النموذج: البند من العقد ومرة واحدة</summary>
        public static Dictionary<int, (decimal Quantity, string? Note)> Statements(IEnumerable<SupervisionPriceMatchLineFormDto> lines, IReadOnlySet<int> contractItemIds)
        {
            var statements = new Dictionary<int, (decimal, string?)>();
            foreach (var line in lines)
            {
                if (!contractItemIds.Contains(line.ContractItemId)) throw new KeyNotFoundException("بند غير موجود في هذا العقد — أعد تحميل الصفحة");
                if (!statements.TryAdd(line.ContractItemId, (line.StatementsQuantity ?? 0, SupervisionRules.Clean(line.Note))))
                    throw new InvalidOperationException("بند مكرر في المطابقة — يُدرج مرة واحدة");
            }
            return statements;
        }

        /// <summary>
        /// بنود المطابقة بترتيب العقد: ما له كمية معتمدة أو كمية في الكشوف أو ملاحظة. بند نُفّذ ولم يُكتب في الكشوف يظهر فيها بصفر،
        /// فلا يضيع حق المقاول فيه.
        /// </summary>
        /// <param name="all">بنود العقد كلها (قالب Excel)</param>
        public static List<SupervisionPriceMatchRow> Rows(IEnumerable<SupervisionContractItemDto> items, IReadOnlyDictionary<int, decimal> approved,
            IReadOnlyDictionary<int, (decimal Quantity, string? Note)> statements, bool all = false) =>
            items.Select(item =>
                {
                    var (quantity, note) = statements.GetValueOrDefault(item.Id);
                    return new SupervisionPriceMatchRow(item, quantity, approved.GetValueOrDefault(item.Id), note);
                })
                .Where(r => all || r.Approved > 0 || r.Statements > 0 || r.Note != null)
                .ToList();

        /// <summary>يكتب البنود على المطابقة: يعدّل الموجود ويضيف الجديد ويحذف ما غاب</summary>
        public static void Write(SupervisionPriceMatch match, IReadOnlyCollection<SupervisionPriceMatchRow> rows)
        {
            var ids = rows.Select(r => r.Item.Id).ToHashSet();
            match.Lines.RemoveAll(l => !ids.Contains(l.ContractItemId));
            var saved = match.Lines.ToDictionary(l => l.ContractItemId);
            foreach (var row in rows)
            {
                if (!saved.TryGetValue(row.Item.Id, out var line)) match.Lines.Add(line = new SupervisionPriceMatchLine { ContractItemId = row.Item.Id });
                line.StatementsQuantity = row.Statements;
                line.ApprovedQuantity = row.Approved;
                line.UnitPrice = row.Item.UnitPrice;
                line.Note = row.Note;
            }
        }

        public static SupervisionPriceMatchLineDto ToDto(SupervisionPriceMatchRow row, int id) => new()
        {
            Id = id,
            ContractItemId = row.Item.Id,
            Code = row.Item.Code,
            Description = row.Item.Description,
            Unit = row.Item.Unit,
            StatementsQuantity = row.Statements,
            ApprovedQuantity = row.Approved,
            UnitPrice = row.Item.UnitPrice,
            Note = row.Note
        };

        /// <summary>الفروق والخلاصة من البنود (الحساب نفسه في استعلام القائمة)</summary>
        public static void Summarize(SupervisionPriceMatchDto dto)
        {
            foreach (var line in dto.Lines)
            {
                line.Difference = line.ApprovedQuantity - line.StatementsQuantity;
                line.DifferenceValue = SupervisionRules.LineTotal(line.Difference, line.UnitPrice);
            }
            dto.LinesCount = dto.Lines.Count;
            dto.DifferencesCount = dto.Lines.Count(l => l.Difference != 0);
            dto.ApprovedTotal = dto.Lines.Sum(l => SupervisionRules.LineTotal(l.ApprovedQuantity, l.UnitPrice));
            dto.StatementsTotal = dto.Lines.Sum(l => SupervisionRules.LineTotal(l.StatementsQuantity, l.UnitPrice));
            dto.ToDeduct = -dto.Lines.Where(l => l.Difference < 0).Sum(l => l.DifferenceValue);
            dto.ToAdd = dto.Lines.Where(l => l.Difference > 0).Sum(l => l.DifferenceValue);
            dto.Net = dto.ToAdd - dto.ToDeduct;
        }
    }
}
