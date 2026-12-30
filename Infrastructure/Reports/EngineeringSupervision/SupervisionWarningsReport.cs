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
    public class SupervisionWarningsReport : SupervisionReport
    {
        private const string Reason = "reason";

        public SupervisionWarningsReport(DataContext db) : base(db) { }

        public override string Key => "supervision-warnings";
        public override string Title => "إنذارات المقاولين";
        public override string Description => "الإنذارات بمخالفاتها والمطلوب فيها ومهلها، وما انتهت مهلته منها";
        public override string Permission => "ExportSupervisionWarningsReport";

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            var filters = await ScopeFiltersAsync(viewer, ct);
            filters.Add(await ContractorFilterAsync(viewer, ct));
            filters.Add(EnumFilter<SupervisionWarningReason>(Reason, "المخالفة", SupervisionRules.Name));
            filters.Add(EnumFilter(Status, "حالة الإنذار", SupervisionRules.Name,
                [SupervisionDocumentStatus.Draft, SupervisionDocumentStatus.PendingSignatures, SupervisionDocumentStatus.Archived, SupervisionDocumentStatus.Rejected]));
            filters.AddRange(Between("تاريخ الإنذار"));
            return filters;
        }

        public override async Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var (f, branch, today) = (run.Filters, BranchOf(run), DateTime.Today);
            var query = Db.SupervisionWarnings.AsNoTracking().Where(w => w.Document.Status != SupervisionDocumentStatus.Cancelled && (branch == null || w.Document.BranchId == branch));
            if (f.Int(Project) is int project) query = query.Where(w => w.Document.ProjectId == project);
            if (f.Int(Contractor) is int contractor) query = query.Where(w => w.Document.Contract!.ContractorId == contractor);
            if (f.Int(Reason) is int reason) query = query.Where(w => (int)w.Reason == reason);
            if (f.Int(Status) is int status) query = query.Where(w => (int)w.Document.Status == status);
            if (f.Date(From) is DateTime from) query = query.Where(w => w.Document.DocumentDate >= from);
            if (f.EndOfDay(To) is DateTime to) query = query.Where(w => w.Document.DocumentDate <= to);

            var (rows, total) = await RowsAsync(query.OrderByDescending(w => w.Document.DocumentDate).ThenByDescending(w => w.DocumentId).Select(w => w.DocumentId), run,
                ids => Db.SupervisionWarnings.AsNoTracking().Where(w => ids.Contains(w.DocumentId)).Select(w => new
                {
                    w.DocumentId, ContractId = w.Document.ContractId!.Value, w.Document.Number, w.Document.DocumentDate, w.Document.Status, w.Reason, w.RequiredAction, w.Deadline
                }), w => w.DocumentId, ct);
            var contracts = (await ForAsync(rows.Select(w => w.ContractId), ids => Db.SupervisionContracts.AsNoTracking().Where(c => ids.Contains(c.Id)).Select(c => new
            {
                c.Id, c.Number, c.Title, c.Status, BranchName = c.Project.Branch.Name, ProjectCode = c.Project.Code, ContractorName = c.Contractor.Name
            }), ct)).ToDictionary(c => c.Id);

            return Build(run, rows.Select(w => new { W = w, C = contracts[w.ContractId] }).ToList(), total,
            [
                new(Col("الفرع"), r => r.C.BranchName, branch == null),
                new(Col("كود المشروع"), r => r.C.ProjectCode),
                new(Col("المقاول"), r => r.C.ContractorName),
                new(Col("رقم العقد"), r => r.C.Number),
                new(Col("موضوع العقد", print: false), r => r.C.Title),
                new(Col("حالة العقد", print: false), r => SupervisionRules.Name(r.C.Status)),
                new(Col("رقم الإنذار"), r => r.W.Number),
                new(Col("تاريخ الإنذار", Ct.Date), r => r.W.DocumentDate),
                new(Col("الحالة"), r => SupervisionRules.Name(r.W.Status)),
                new(Col("المخالفة"), r => SupervisionRules.Name(r.W.Reason)),
                new(Col("المطلوب من المقاول"), r => r.W.RequiredAction),
                new(Col("المهلة حتى", Ct.Date), r => r.W.Deadline),
                new(Col("انتهت المهلة"), r => Yes(r.W.Status == SupervisionDocumentStatus.Archived && r.W.Deadline < today))
            ]);
        }
    }
}
