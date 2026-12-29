using Application.Common;
using Application.DTOs.Response.Reports;
using Application.Features.EngineeringSupervision;
using Application.Interfaces.Reports;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using static Application.Features.Reports.ReportFilters;

namespace Infrastructure.Reports.EngineeringSupervision
{
    /// <summary>
    /// أساس تقارير الإشراف الهندسي: حدّها حدّ صفحات الإشراف (فرعه، والمؤسسة لنظرة المؤسسة)، وفلاترها المشتركة، وقراءة صفوفها
    /// بلا ترتيب نصوص عريضة ولا أعداد مرتبطة في القاعدة.
    /// </summary>
    public abstract class SupervisionReport : ReportBase
    {
        protected const string Project = "project", Contractor = "contractor", Status = "status", Kind = "kind", Path = "path", Party = "party";

        /// <summary>أرقام الاستعلام الواحد: ما يحجزه من الذاكرة بقدر عددها وأقصى طول لنصوص صفوفها</summary>
        private const int ChunkSize = 400;

        protected SupervisionReport(DataContext db) : base(db) { }

        public override string Group => "الإشراف الهندسي";
        public override bool Landscape => true;

        // ════════════════════ الحد ════════════════════

        /// <summary>null = كل الفروع، 0 = حساب بلا فرع (لا نتائج)</summary>
        protected static int? Limit(Viewer viewer) => SupervisionRules.BranchLimit(viewer);

        /// <summary>فرع المستخدم، أو ما اختاره من له نظرة المؤسسة؛ null = كل الفروع</summary>
        protected static int? BranchOf(ReportRun run) => Limit(run.Viewer) ?? run.Filters.Int(Branch);

        // ════════════════════ الفلاتر ════════════════════

        /// <summary>الفرع (لنظرة المؤسسة وحدها) ثم المشروع</summary>
        protected async Task<List<ReportFilterDto>> ScopeFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            var limit = Limit(viewer);
            List<ReportFilterDto> filters = [];
            if (limit == null)
                filters.Add(Select(Branch, "الفرع", await Db.Branches.AsNoTracking().OrderBy(b => b.Name).Select(b => new ReportOptionDto(b.Id.ToString(), b.Name, null)).ToListAsync(ct)));
            var projects = await Db.SupervisionProjects.AsNoTracking().Where(p => limit == null || p.BranchId == limit)
                .Select(p => new { p.Id, p.BranchId, p.Code, p.Name }).ToListAsync(ct);
            filters.Add(Select(Project, "المشروع", projects.OrderBy(p => p.Code, StringComparer.CurrentCulture)
                .Select(p => new ReportOptionDto(p.Id.ToString(), $"{p.Code} — {p.Name}", limit == null ? p.BranchId.ToString() : null)), dependsOn: limit == null ? Branch : null));
            return filters;
        }

        /// <summary>مقاولو العقود أو أصحاب العروض ضمن الحد، لا سجل المقاولين كله</summary>
        protected async Task<ReportFilterDto> ContractorFilterAsync(Viewer viewer, CancellationToken ct, bool contracts = true, bool bids = false)
        {
            var limit = Limit(viewer);
            Dictionary<int, string> names = [];
            if (contracts)
                foreach (var c in await Db.SupervisionContracts.AsNoTracking().Where(c => limit == null || c.Project.BranchId == limit)
                             .Select(c => new { c.ContractorId, c.Contractor.Name }).Distinct().ToListAsync(ct)) names[c.ContractorId] = c.Name;
            if (bids)
                foreach (var b in await Db.SupervisionBids.AsNoTracking().Where(b => limit == null || b.Tender.Project.BranchId == limit)
                             .Select(b => new { b.ContractorId, b.Contractor.Name }).Distinct().ToListAsync(ct)) names[b.ContractorId] = b.Name;
            return Select(Contractor, "المقاول", names.OrderBy(n => n.Value, StringComparer.CurrentCulture).Select(n => new ReportOptionDto(n.Key.ToString(), n.Value)));
        }

        protected async Task<ReportFilterDto> PartyFilterAsync(Viewer viewer, CancellationToken ct)
        {
            var limit = Limit(viewer);
            var parties = await Db.SupervisionTenders.AsNoTracking().Where(t => limit == null || t.Project.BranchId == limit).Select(t => t.RequestingParty).Distinct().ToListAsync(ct);
            return Select(Party, "الجهة الطالبة", parties.Order(StringComparer.CurrentCulture).Select(p => new ReportOptionDto(p, p)));
        }

        protected static ReportFilterDto PathFilter() => EnumFilter<SupervisionTenderPath>(Path, "مسار التعاقد", SupervisionRules.Name);

        protected static ReportFilterDto EnumFilter<T>(string key, string label, Func<T, string> name, IEnumerable<T>? values = null, string? hint = null) where T : struct, Enum =>
            Select(key, label, (values ?? Enum.GetValues<T>()).Select(v => new ReportOptionDto(Convert.ToInt32(v).ToString(), name(v))), hint: hint);

        /// <summary>فترة باسم تاريخها، فلا يُسأل أي تاريخ هي</summary>
        protected static IEnumerable<ReportFilterDto> Between(string what, DateTime? from = null, DateTime? to = null) =>
            [Date(From, $"{what} من", from), Date(To, $"{what} إلى", to)];

        // ════════════════════ الصفوف ════════════════════

        /// <summary>
        /// العدد، ثم أرقام الصفوف بترتيبها، ثم الصفوف نفسها بأرقامها: ترتيب صفوف عريضة في القاعدة يطلب من الذاكرة بقدر نصوصها كلها.
        /// </summary>
        protected static async Task<(List<T> Rows, int Total)> RowsAsync<T>(IQueryable<int> ordered, ReportRun run, Func<List<int>, IQueryable<T>> read, Func<T, int> id, CancellationToken ct)
        {
            var total = await ordered.CountAsync(ct);
            if (run.Strict && total > run.Limit) return ([], total);
            var ids = await ordered.Take(run.Limit).ToListAsync(ct);
            var rows = (await ForAsync(ids, read, ct)).ToDictionary(id);
            return (ids.Where(rows.ContainsKey).Select(i => rows[i]).ToList(), total);
        }

        /// <summary>ما يُعرض من صفوف حُسبت في الذاكرة: حدّ التشغيل، ولا شيء حين يُرفض التصدير لكثرتها</summary>
        protected static List<T> Shown<T>(ReportRun run, IReadOnlyCollection<T> rows) => run.Strict && rows.Count > run.Limit ? [] : [.. rows.Take(run.Limit)];

        /// <summary>ما يخص هذه الأرقام، دفعة دفعة</summary>
        protected static async Task<List<T>> ForAsync<T>(IEnumerable<int> ids, Func<List<int>, IQueryable<T>> read, CancellationToken ct)
        {
            List<T> rows = [];
            foreach (var chunk in ids.Distinct().Chunk(ChunkSize)) rows.AddRange(await read([.. chunk]).ToListAsync(ct));
            return rows;
        }

        protected static async Task<List<T>> ForAsync<T>(IEnumerable<int> ids, Func<IReadOnlyCollection<int>, Task<List<T>>> read)
        {
            List<T> rows = [];
            foreach (var chunk in ids.Distinct().Chunk(ChunkSize)) rows.AddRange(await read(chunk));
            return rows;
        }

        /// <param name="total">عدد الصفوف كلها؛ فارغ = المعطاة هي الكل ويُقصّ منها بحد التشغيل</param>
        protected static ReportTableDto Build<T>(ReportRun run, IReadOnlyCollection<T> rows, int? total, IEnumerable<SupervisionReportColumn<T>> columns)
        {
            var shown = columns.Where(c => c.When).ToList();
            List<object?[]> Values(IEnumerable<T> of) => of.Select(r => shown.Select(c => c.Value(r)).ToArray()).ToList();
            var headers = shown.Select(c => c.Column).ToList();
            if (total is int all) return Table(headers, Values(rows), all);
            return Table(headers, Values(Shown(run, rows)), rows.Count);
        }

        // ════════════════════ القيم ════════════════════

        /// <summary>المبلغ في عمود عملته وحده: مجموع العمود بعملة واحدة</summary>
        protected static decimal? In(SupervisionCurrency column, SupervisionCurrency currency, decimal? amount) => column == currency ? amount : null;

        protected static string? Yes(bool value, string text = "نعم") => value ? text : null;
    }
}
