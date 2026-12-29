using Application.Common;
using Application.DTOs.Response.Reports;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.Reports;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Ct = Application.DTOs.Response.Reports.ReportColumnType;
using static Application.Features.Reports.ReportFilters;

namespace Infrastructure.Reports.EngineeringSupervision
{
    /// <summary>سجل الوثائق (الصادرة عن الإدارة والواردة من الفرع المنفّذ): الأنواع التي يراها المستخدم في صفحة الوثائق وحدها</summary>
    public class SupervisionDocumentsReport : SupervisionReport
    {
        private const string Source = "source";

        public SupervisionDocumentsReport(DataContext db) : base(db) { }

        public override string Key => "supervision-documents";
        public override string Title => "سجل الوثائق";
        public override string Description => "الوثائق الصادرة والواردة بأرقامها وتواريخها وحالتها وتواقيعها (الأنواع التي تملك عرضها)";
        public override string Permission => "ExportSupervisionDocumentsReport";

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            List<ReportFilterDto> filters = [.. Between("تاريخ الوثيقة", YearStart, YearEnd), .. await ScopeFiltersAsync(viewer, ct)];
            filters.Add(EnumFilter(Kind, "نوع الوثيقة", SupervisionRules.Name, SupervisionDocumentRules.VisibleKinds(viewer)));
            filters.Add(EnumFilter<SupervisionDocumentSource>(Source, "المصدر", SupervisionRules.Name));
            filters.Add(EnumFilter<SupervisionDocumentStatus>(Status, "الحالة", SupervisionRules.Name));
            return filters;
        }

        public override async Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var (f, branch) = (run.Filters, BranchOf(run));
            var kinds = SupervisionDocumentRules.VisibleKinds(run.Viewer);
            var query = Db.SupervisionDocuments.AsNoTracking().Where(d => kinds.Contains(d.Kind) && (branch == null || d.BranchId == branch));
            if (f.Date(From) is DateTime from) query = query.Where(d => d.DocumentDate >= from);
            if (f.EndOfDay(To) is DateTime to) query = query.Where(d => d.DocumentDate <= to);
            if (f.Int(Project) is int project) query = query.Where(d => d.ProjectId == project);
            if (f.Int(Kind) is int kind) query = query.Where(d => (int)d.Kind == kind);
            if (f.Int(Source) is int source) query = query.Where(d => (int)d.Source == source);
            if (f.Int(Status) is int status) query = query.Where(d => (int)d.Status == status);

            var (rows, total) = await RowsAsync(query.OrderByDescending(d => d.DocumentDate).ThenByDescending(d => d.Id).Select(d => d.Id), run,
                ids => Db.SupervisionDocuments.AsNoTracking().Where(d => ids.Contains(d.Id)).Select(d => new
                {
                    d.Id, d.Number, d.PaperNumber, d.Kind, d.Source, d.DocumentDate, d.Status, d.StatusReason, d.Summary, BranchName = d.Branch.Name,
                    ProjectCode = d.Project == null ? null : d.Project.Code, ProjectName = d.Project == null ? null : d.Project.Name,
                    ContractNumber = d.Contract == null ? null : d.Contract.Number, ContractorName = d.Contract == null ? null : d.Contract.Contractor.Name,
                    TenderNumber = d.Tender == null ? null : d.Tender.Number, CreatedByName = d.CreatedBy.FullName
                }), d => d.Id, ct);

            var documents = rows.Select(d => d.Id).ToList();
            var signatures = (await ForAsync(documents, ids => Db.SupervisionApprovals.AsNoTracking().Where(a => a.Kind != SupervisionApprovalKind.PaperName && ids.Contains(a.DocumentId))
                    .GroupBy(a => a.DocumentId).Select(g => new { g.Key, Count = g.Count(), Signed = g.Count(a => a.Decision == SupervisionApprovalDecision.Approved || a.Decision == SupervisionApprovalDecision.ApprovedWithNotes) }),
                ct)).ToDictionary(s => s.Key);
            var scans = (await ForAsync(documents, ids => Db.SupervisionAttachments.AsNoTracking()
                .Where(a => a.DocumentId != null && ids.Contains(a.DocumentId.Value) && a.Kind == SupervisionAttachmentKind.SignedDocument).Select(a => a.DocumentId!.Value).Distinct(), ct)).ToHashSet();

            return Build(run, rows, total,
            [
                new(Col("الفرع"), r => r.BranchName, branch == null),
                new(Col("الرقم"), r => r.Number),
                new(Col("رقم الورقة", print: false), r => r.PaperNumber),
                new(Col("النوع"), r => SupervisionRules.Name(r.Kind)),
                new(Col("المصدر", print: false), r => SupervisionRules.Name(r.Source)),
                new(Col("التاريخ", Ct.Date), r => r.DocumentDate),
                new(Col("كود المشروع"), r => r.ProjectCode),
                new(Col("المشروع", print: false), r => r.ProjectName),
                new(Col("العقد أو العملية"), r => r.ContractNumber ?? r.TenderNumber),
                new(Col("المقاول"), r => r.ContractorName),
                new(Col("الملخص"), r => r.Summary),
                new(Col("الحالة"), r => SupervisionRules.Name(r.Status)),
                new(Col("التواقيع"), r => signatures.TryGetValue(r.Id, out var s) ? $"{s.Signed} من {s.Count}" : null),
                new(Col("صورتها الموقّعة", print: false), r => scans.Contains(r.Id) ? "مرفوعة" : null),
                new(Col("سبب الحالة", print: false), r => r.StatusReason),
                new(Col("أعدّها"), r => r.CreatedByName)
            ]);
        }
    }
}
