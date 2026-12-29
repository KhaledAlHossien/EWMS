using Application.Common;
using Application.DTOs.Response.Reports;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Visits;
using Application.Interfaces.Reports;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Infrastructure.Persistence.Repositories.EngineeringSupervision;
using Microsoft.EntityFrameworkCore;
using Ct = Application.DTOs.Response.Reports.ReportColumnType;
using static Application.Features.Reports.ReportFilters;

namespace Infrastructure.Reports.EngineeringSupervision
{
    /// <summary>الزيارات الميدانية: من خرج ومتى، ومتى أُدخلت نتائجها، وما فُتح وأُغلق فيها من ملاحظات</summary>
    public class SupervisionVisitsReport : SupervisionReport
    {
        private const string Type = "type";

        private static readonly SupervisionVisitType[] Types = [SupervisionVisitType.Periodic, SupervisionVisitType.Final, SupervisionVisitType.Emergency];

        public SupervisionVisitsReport(DataContext db) : base(db) { }

        public override string Key => "supervision-visits";
        public override string Title => "الزيارات الميدانية";
        public override string Description => "الزيارات بمواعيدها وفرقها وحالة نتائجها، وعدد الأعمال غير المطابقة والملاحظات المفتوحة والمغلقة فيها";
        public override string Permission => "ExportSupervisionVisitsReport";

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            List<ReportFilterDto> filters = [.. Between("موعد الزيارة", MonthStart, MonthStart.AddMonths(1).AddDays(-1)), .. await ScopeFiltersAsync(viewer, ct)];
            filters.Add(await ContractorFilterAsync(viewer, ct));
            filters.Add(EnumFilter(Type, "نوع الزيارة", SupervisionRules.Name, Types));
            filters.Add(EnumFilter<SupervisionVisitState>(Status, "الحالة", SupervisionRules.Name));
            return filters;
        }

        public override async Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var (f, branch, now) = (run.Filters, BranchOf(run), DateTime.Now);
            var query = Db.SupervisionDocuments.AsNoTracking().Where(d => d.Kind == SupervisionDocumentKind.FieldVisit && (branch == null || d.BranchId == branch));
            if (f.Date(From) is DateTime from) query = query.Where(d => d.Visit!.PlannedAt >= from);
            if (f.EndOfDay(To) is DateTime to) query = query.Where(d => d.Visit!.PlannedAt <= to);
            if (f.Int(Project) is int project) query = query.Where(d => d.ProjectId == project);
            if (f.Int(Contractor) is int contractor) query = query.Where(d => d.Contract!.ContractorId == contractor);
            if (f.Int(Type) is int type) query = query.Where(d => (int)d.Visit!.VisitType == type);
            if (f.Int(Status) is int state) query = SupervisionVisitService.InState(query, (SupervisionVisitState)state, now);

            var (rows, total) = await RowsAsync(query.OrderByDescending(d => d.Visit!.PlannedAt).ThenByDescending(d => d.Id).Select(d => d.Id), run,
                ids => Db.SupervisionVisits.AsNoTracking().Where(v => ids.Contains(v.DocumentId)).Select(v => new
                {
                    Id = v.DocumentId, v.Document.Number, v.Document.Status, v.VisitType, v.PlannedAt, v.VisitedAt, v.EnteredAt, v.WorkProgressPercent, v.Recommendations, v.NextVisitDate,
                    BranchName = v.Document.Branch.Name, ProjectCode = v.Document.Project!.Code, ProjectName = v.Document.Project.Name,
                    ContractNumber = v.Document.Contract!.Number, ContractorName = v.Document.Contract.Contractor.Name
                }), v => v.Id, ct);

            var visits = rows.Select(v => v.Id).ToList();
            var team = (await ForAsync(visits, ids => Db.SupervisionApprovals.AsNoTracking().Where(a => a.Kind == SupervisionApprovalKind.PaperName && ids.Contains(a.DocumentId))
                .Select(a => new { a.DocumentId, a.SortOrder, Name = a.User != null ? a.User.FullName : a.PersonName }), ct)).ToLookup(a => a.DocumentId);
            var nonConforming = await CountAsync(visits, ids => Db.SupervisionVisitChecks.Where(c => ids.Contains(c.VisitId) && c.Result == SupervisionCheckResult.NonConforming).GroupBy(c => c.VisitId), ct);
            var opened = await CountAsync(visits, ids => Db.SupervisionFindings.Where(x => ids.Contains(x.OpenedInDocumentId)).GroupBy(x => x.OpenedInDocumentId), ct);
            var closed = await CountAsync(visits, ids => Db.SupervisionFindingFollowUps.Where(u => ids.Contains(u.DocumentId) && u.Result == SupervisionFollowUpResult.Closed).GroupBy(u => u.DocumentId), ct);

            return Build(run, rows, total,
            [
                new(Col("الفرع"), r => r.BranchName, branch == null),
                new(Col("الرقم"), r => r.Number),
                new(Col("النوع"), r => SupervisionRules.Name(r.VisitType)),
                new(Col("كود المشروع"), r => r.ProjectCode),
                new(Col("المشروع", print: false), r => r.ProjectName),
                new(Col("رقم العقد"), r => r.ContractNumber),
                new(Col("المقاول"), r => r.ContractorName),
                new(Col("الموعد", Ct.DateTime), r => r.PlannedAt),
                new(Col("تمت في", Ct.DateTime), r => r.VisitedAt),
                new(Col("أُدخلت بعد (يوم)", Ct.Number, print: false), r => r.VisitedAt is DateTime visited && r.EnteredAt is DateTime entered ? Math.Max(0, (entered.Date - visited.Date).Days) : null),
                new(Col("الحالة"), r => SupervisionRules.Name(SupervisionVisitRules.StateOf(r.Status, r.EnteredAt, r.PlannedAt, now))),
                new(Col("فريق الزيارة"), r => string.Join("، ", team[r.Id].OrderBy(a => a.SortOrder).Select(a => a.Name))),
                new(Col("الإنجاز المقدّر %", Ct.Decimal), r => r.WorkProgressPercent),
                new(Col("أعمال غير مطابقة", Ct.Number, sum: true), r => nonConforming.GetValueOrDefault(r.Id)),
                new(Col("ملاحظات فُتحت", Ct.Number, sum: true), r => opened.GetValueOrDefault(r.Id)),
                new(Col("ملاحظات أُغلقت", Ct.Number, sum: true), r => closed.GetValueOrDefault(r.Id)),
                new(Col("الزيارة التالية", Ct.Date, print: false), r => r.NextVisitDate),
                new(Col("التوصيات", print: false), r => r.Recommendations)
            ]);
        }

        private static async Task<Dictionary<int, int>> CountAsync<T>(List<int> visits, Func<List<int>, IQueryable<IGrouping<int, T>>> groups, CancellationToken ct) =>
            (await ForAsync(visits, ids => groups(ids).Select(g => new { g.Key, Count = g.Count() }), ct)).ToDictionary(g => g.Key, g => g.Count);
    }
}
