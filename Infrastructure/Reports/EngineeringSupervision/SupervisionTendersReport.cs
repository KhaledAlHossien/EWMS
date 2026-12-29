using Application.Common;
using Application.DTOs.Response.Reports;
using Application.Features.EngineeringSupervision;
using Application.Interfaces.Reports;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Ct = Application.DTOs.Response.Reports.ReportColumnType;
using static Application.Features.Reports.ReportFilters;

namespace Infrastructure.Reports.EngineeringSupervision
{
    /// <summary>سجل عمليات التعاقد بعروضها وترسيتها وعقدها</summary>
    public class SupervisionTendersReport : SupervisionReport
    {
        public SupervisionTendersReport(DataContext db) : base(db) { }

        public override string Key => "supervision-tenders";
        public override string Title => "سجل عمليات التعاقد";
        public override string Description => "العمليات بمسارها وحالتها ومواعيد تقديمها وعدد عروضها والفائز وقيمة الترسية، وسبب الفشل أو الإلغاء";
        public override string Permission => "ExportSupervisionTendersReport";

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            List<ReportFilterDto> filters = [.. Between("تاريخ الطلب", YearStart, YearEnd), .. await ScopeFiltersAsync(viewer, ct)];
            filters.Add(PathFilter());
            filters.Add(EnumFilter<SupervisionTenderStatus>(Status, "الحالة", SupervisionRules.Name));
            filters.Add(await PartyFilterAsync(viewer, ct));
            return filters;
        }

        public override async Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var (f, branch) = (run.Filters, BranchOf(run));
            var query = Db.SupervisionTenders.AsNoTracking().Where(t => branch == null || t.Project.BranchId == branch);
            if (f.Date(From) is DateTime from) query = query.Where(t => t.CreatedAt >= from);
            if (f.EndOfDay(To) is DateTime to) query = query.Where(t => t.CreatedAt <= to);
            if (f.Int(Project) is int project) query = query.Where(t => t.ProjectId == project);
            if (f.Int(Path) is int path) query = query.Where(t => (int)t.Path == path);
            if (f.Int(Status) is int status) query = query.Where(t => (int)t.Status == status);
            if (f.Text(Party) is string party) query = query.Where(t => t.RequestingParty == party);

            var (rows, total) = await RowsAsync(query.OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id).Select(t => t.Id), run,
                ids => Db.SupervisionTenders.AsNoTracking().Where(t => ids.Contains(t.Id)).Select(t => new
                {
                    t.Id, t.Number, t.Title, t.Path, t.Status, t.StatusSince, t.RequestingParty, t.Attempt, t.CreatedAt, t.AnnouncementNumber, t.OpensAt, t.ClosesAt,
                    t.Currency, t.EstimatedValue, t.SecretValue, t.ClosingCause, t.ClosingReason, ProjectCode = t.Project.Code, ProjectName = t.Project.Name, BranchName = t.Project.Branch.Name
                }), t => t.Id, ct);

            var tenders = rows.Select(t => t.Id).ToList();
            var bids = (await ForAsync(tenders, ids => Db.SupervisionBids.AsNoTracking().Where(b => ids.Contains(b.TenderId)).Select(b => new { b.TenderId, b.Status }), ct)).ToLookup(b => b.TenderId, b => b.Status);
            var awards = (await ForAsync(tenders, ids => Db.SupervisionTenderAwards.AsNoTracking()
                    .Where(a => ids.Contains(a.Document.TenderId!.Value) && a.Document.Status == SupervisionDocumentStatus.Archived && a.Bid.Status == SupervisionBidStatus.Awarded)
                    .Select(a => new { TenderId = a.Document.TenderId!.Value, a.DocumentId, a.Bid.Contractor.Name, a.Value }), ct)).ToLookup(a => a.TenderId);
            var contracts = (await ForAsync(tenders, ids => Db.SupervisionContracts.AsNoTracking()
                    .Where(c => c.TenderId != null && ids.Contains(c.TenderId.Value) && c.Status != SupervisionContractStatus.Cancelled)
                    .Select(c => new { TenderId = c.TenderId!.Value, c.Number, c.Status }), ct)).ToLookup(c => c.TenderId);

            return Build(run, rows.Select(t => new { T = t, Bids = bids[t.Id].ToList(), Award = awards[t.Id].MaxBy(a => a.DocumentId), Contract = contracts[t.Id].FirstOrDefault() }).ToList(), total,
            [
                new(Col("الفرع"), r => r.T.BranchName, branch == null),
                new(Col("رقم العملية"), r => r.T.Number),
                new(Col("موضوع التعاقد"), r => r.T.Title),
                new(Col("كود المشروع"), r => r.T.ProjectCode),
                new(Col("المشروع", print: false), r => r.T.ProjectName),
                new(Col("الجهة الطالبة"), r => r.T.RequestingParty),
                new(Col("المسار"), r => SupervisionRules.Name(r.T.Path)),
                new(Col("المرة", Ct.Number, print: false), r => r.T.Attempt),
                new(Col("تاريخ الطلب", Ct.Date), r => r.T.CreatedAt.Date),
                new(Col("رقم الإعلان", print: false), r => r.T.AnnouncementNumber),
                new(Col("بداية التقديم", Ct.DateTime, print: false), r => r.T.OpensAt),
                new(Col("نهاية التقديم", Ct.DateTime), r => r.T.ClosesAt),
                new(Col("الحالة"), r => SupervisionRules.Name(r.T.Status)),
                new(Col("في حالتها منذ", Ct.Date, print: false), r => r.T.StatusSince.Date),
                new(Col("العروض المستلمة", Ct.Number, sum: true), r => r.Bids.Count),
                new(Col("المستبعدة والراسبة", Ct.Number, print: false, sum: true), r => r.Bids.Count(b => b is SupervisionBidStatus.Excluded or SupervisionBidStatus.TechnicallyFailed)),
                new(Col("الفائز"), r => r.Award?.Name),
                new(Col("العملة"), r => SupervisionRules.Name(r.T.Currency)),
                new(Col("قيمة الترسية", Ct.Money), r => r.Award?.Value),
                new(Col("الكلفة التقديرية", Ct.Money, print: false), r => r.T.EstimatedValue, run.Viewer.Has(SupervisionPermissions.ViewEstimatedPrices)),
                new(Col("السعر السري", Ct.Money, print: false), r => r.T.SecretValue, run.Viewer.Has(SupervisionPermissions.ViewTenderSecretValue)),
                new(Col("رقم العقد", print: false), r => r.Contract == null ? null : r.Contract.Number ?? SupervisionRules.Name(r.Contract.Status)),
                new(Col("سبب الفشل أو الإلغاء"), r => r.T.ClosingCause is { } cause ? SupervisionRules.Name(cause) : null),
                new(Col("تفصيل السبب", print: false), r => r.T.ClosingReason)
            ]);
        }
    }
}
