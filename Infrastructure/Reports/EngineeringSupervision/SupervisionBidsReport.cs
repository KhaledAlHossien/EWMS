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
    /// <summary>العروض المستلمة وما آل إليه كل منها</summary>
    public class SupervisionBidsReport : SupervisionReport
    {
        public SupervisionBidsReport(DataContext db) : base(db) { }

        public override string Key => "supervision-bids";
        public override string Title => "عروض المتقدمين";
        public override string Description => "كل عرض استُلم: صاحبه ودرجتاه وسعره بعد الفض المالي ونتيجته، وسبب الاستبعاد";
        public override string Permission => "ExportSupervisionBidsReport";

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            List<ReportFilterDto> filters = [.. Between("تاريخ الاستلام", YearStart, YearEnd), .. await ScopeFiltersAsync(viewer, ct)];
            filters.Add(PathFilter());
            filters.Add(EnumFilter<SupervisionBidStatus>(Status, "نتيجة العرض", SupervisionRules.Name));
            filters.Add(await ContractorFilterAsync(viewer, ct, contracts: false, bids: true));
            return filters;
        }

        public override async Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var (f, branch) = (run.Filters, BranchOf(run));
            var query = Db.SupervisionBids.AsNoTracking().Where(b => branch == null || b.Tender.Project.BranchId == branch);
            if (f.Date(From) is DateTime from) query = query.Where(b => b.ReceivedAt >= from);
            if (f.EndOfDay(To) is DateTime to) query = query.Where(b => b.ReceivedAt <= to);
            if (f.Int(Project) is int project) query = query.Where(b => b.Tender.ProjectId == project);
            if (f.Int(Path) is int path) query = query.Where(b => (int)b.Tender.Path == path);
            if (f.Int(Status) is int status) query = query.Where(b => (int)b.Status == status);
            if (f.Int(Contractor) is int contractor) query = query.Where(b => b.ContractorId == contractor);

            var (rows, total) = await RowsAsync(query.OrderByDescending(b => b.TenderId).ThenBy(b => b.Sequence).Select(b => b.Id), run,
                ids => Db.SupervisionBids.AsNoTracking().Where(b => ids.Contains(b.Id)).Select(b => new
                {
                    b.Id, b.Sequence, b.ReceivedAt, b.Status, b.ExclusionReason, b.DocsScore, b.TechnicalScore, b.Price, b.DurationDays, ContractorName = b.Contractor.Name,
                    TenderNumber = b.Tender.Number, b.Tender.Title, b.Tender.Path, b.Tender.Currency, ProjectCode = b.Tender.Project.Code, BranchName = b.Tender.Project.Branch.Name
                }), b => b.Id, ct);

            return Build(run, rows, total,
            [
                new(Col("الفرع"), r => r.BranchName, branch == null),
                new(Col("رقم العملية"), r => r.TenderNumber),
                new(Col("موضوع التعاقد"), r => r.Title),
                new(Col("كود المشروع"), r => r.ProjectCode),
                new(Col("المسار", print: false), r => SupervisionRules.Name(r.Path)),
                new(Col("رقم العرض", Ct.Number), r => r.Sequence),
                new(Col("المتقدم"), r => r.ContractorName),
                new(Col("تاريخ الاستلام", Ct.DateTime), r => r.ReceivedAt),
                new(Col("درجة الوثائق", Ct.Decimal), r => r.DocsScore),
                new(Col("الدرجة الفنية", Ct.Decimal), r => r.TechnicalScore),
                new(Col("السعر", Ct.Money), r => r.Price),
                new(Col("العملة"), r => SupervisionRules.Name(r.Currency)),
                new(Col("مدة التنفيذ (يوم)", Ct.Number), r => r.DurationDays),
                new(Col("النتيجة"), r => SupervisionRules.Name(r.Status)),
                new(Col("سبب الاستبعاد"), r => r.ExclusionReason)
            ]);
        }
    }
}
