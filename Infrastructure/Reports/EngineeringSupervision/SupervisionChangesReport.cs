using Application.Common;
using Application.DTOs.Response.Reports;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Changes;
using Application.Interfaces.Reports;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Ct = Application.DTOs.Response.Reports.ReportColumnType;
using static Application.Features.Reports.ReportFilters;

namespace Infrastructure.Reports.EngineeringSupervision
{
    /// <summary>أوامر التغيير وملاحقها. أعمدة المجاميع للمعتمد وحده، وأثر ما لم يُعتمد في عموده</summary>
    public class SupervisionChangesReport : SupervisionReport
    {
        private const string Requester = "requester";

        public SupervisionChangesReport(DataContext db) : base(db) { }

        public override string Key => "supervision-changes";
        public override string Title => "أوامر التغيير وملاحق العقود";
        public override string Description => "كل أمر بجهة طلبه وأثره على قيمة العقد ومدته، وما بلغته الزيادات والنواقص من قيمة العقد الأصلية، وملحقه";
        public override string Permission => "ExportSupervisionChangesReport";

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            var filters = await ScopeFiltersAsync(viewer, ct);
            filters.Add(await ContractorFilterAsync(viewer, ct));
            filters.Add(EnumFilter<SupervisionChangeRequester>(Requester, "جهة الطلب", SupervisionRules.Name));
            filters.Add(EnumFilter(Status, "حالة الأمر", SupervisionRules.Name,
                [SupervisionDocumentStatus.Draft, SupervisionDocumentStatus.PendingSignatures, SupervisionDocumentStatus.Archived, SupervisionDocumentStatus.Rejected]));
            filters.AddRange(Between("تاريخ الأمر"));
            return filters;
        }

        public override async Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var (f, branch) = (run.Filters, BranchOf(run));
            var query = Db.SupervisionContractChanges.AsNoTracking().Where(c => c.Document.Status != SupervisionDocumentStatus.Cancelled && (branch == null || c.Document.BranchId == branch));
            if (f.Int(Project) is int project) query = query.Where(c => c.Document.ProjectId == project);
            if (f.Int(Contractor) is int contractor) query = query.Where(c => c.Document.Contract!.ContractorId == contractor);
            if (f.Int(Requester) is int requester) query = query.Where(c => (int)c.RequestedBy == requester);
            if (f.Int(Status) is int status) query = query.Where(c => (int)c.Document.Status == status);
            if (f.Date(From) is DateTime from) query = query.Where(c => c.Document.DocumentDate >= from);
            if (f.EndOfDay(To) is DateTime to) query = query.Where(c => c.Document.DocumentDate <= to);

            var (rows, total) = await RowsAsync(query.OrderByDescending(c => c.Document.DocumentDate).ThenByDescending(c => c.DocumentId).Select(c => c.DocumentId), run,
                ids => Db.SupervisionContractChanges.AsNoTracking().Where(c => ids.Contains(c.DocumentId)).Select(c => new
                {
                    c.DocumentId, ContractId = c.Document.ContractId!.Value, c.Document.Number, c.Document.DocumentDate, c.Document.EffectiveDate, c.Document.Status, c.RequestedBy, c.Reason,
                    c.ValueChange, HasLines = c.Lines.Any(), c.ExtensionDays, c.JustifiedDays, c.ValueBefore, c.IncreasesAfter, c.DecreasesAfter, c.ExceptionalDecision
                }), c => c.DocumentId, ct);
            var contracts = (await ForAsync(rows.Select(c => c.ContractId), ids => Db.SupervisionContracts.AsNoTracking().Where(c => ids.Contains(c.Id)).Select(c => new
            {
                c.Id, c.Number, c.Title, c.Currency, c.Value, BranchName = c.Project.Branch.Name, ProjectCode = c.Project.Code, ContractorName = c.Contractor.Name
            }), ct)).ToDictionary(c => c.Id);
            var annexes = (await ForAsync(rows.Select(c => c.DocumentId), ids => Db.SupervisionDocuments.AsNoTracking()
                .Where(d => d.ChangeDocumentId != null && ids.Contains(d.ChangeDocumentId.Value) && d.Status != SupervisionDocumentStatus.Cancelled)
                .Select(d => new { Order = d.ChangeDocumentId!.Value, d.Number, d.DocumentDate, d.Status }), ct)).ToDictionary(d => d.Order);

            return Build(run, rows.Select(c => new { O = c, C = contracts[c.ContractId], Annex = annexes.GetValueOrDefault(c.DocumentId), Approved = c.Status == SupervisionDocumentStatus.Archived }).ToList(), total,
            [
                new(Col("الفرع"), r => r.C.BranchName, branch == null),
                new(Col("كود المشروع"), r => r.C.ProjectCode),
                new(Col("رقم العقد"), r => r.C.Number),
                new(Col("موضوع العقد", print: false), r => r.C.Title),
                new(Col("المقاول"), r => r.C.ContractorName),
                new(Col("رقم الأمر"), r => r.O.Number),
                new(Col("تاريخ الأمر", Ct.Date), r => r.O.DocumentDate),
                new(Col("الحالة"), r => SupervisionRules.Name(r.O.Status)),
                new(Col("تاريخ الاعتماد", Ct.Date, print: false), r => r.O.EffectiveDate),
                new(Col("جهة الطلب"), r => SupervisionRules.Name(r.O.RequestedBy)),
                new(Col("السبب", print: false), r => r.O.Reason),
                new(Col("عملة العقد", print: false), r => SupervisionRules.Name(r.C.Currency)),
                new(Col("القيمة الأصلية", Ct.Money), r => r.C.Value),
                new(Col("التغيير (ل.س)", Ct.Money, sum: true), r => r.Approved ? In(SupervisionCurrency.Syp, r.C.Currency, r.O.ValueChange) : null),
                new(Col("التغيير (دولار)", Ct.Money, sum: true), r => r.Approved ? In(SupervisionCurrency.Usd, r.C.Currency, r.O.ValueChange) : null),
                new(Col("القيمة بعده", Ct.Money), r => r.Approved ? r.O.ValueBefore + r.O.ValueChange : null),
                new(Col("التمديد (يوم)", Ct.Number, sum: true), r => r.Approved ? r.O.ExtensionDays : null),
                new(Col("أيام مبررة", Ct.Number, sum: true), r => r.Approved ? r.O.JustifiedDays : null),
                new(Col("الزيادات من الأصل %", Ct.Decimal), r => PercentOf(r.O.IncreasesAfter, r.C.Value)),
                new(Col("النواقص من الأصل %", Ct.Decimal), r => PercentOf(r.O.DecreasesAfter, r.C.Value)),
                new(Col("القرار الاستثنائي", print: false), r => r.O.ExceptionalDecision),
                new(Col("أثر لم يُعتمد بعد", print: false), r => r.Approved ? null : SupervisionChangeLog.EffectText(r.O.ValueChange, r.O.HasLines, r.O.ExtensionDays, r.O.JustifiedDays, SupervisionRules.Name(r.C.Currency))),
                new(Col("الملحق"), r => r.Annex?.Number),
                new(Col("تاريخ الملحق", Ct.Date, print: false), r => r.Annex?.DocumentDate),
                new(Col("حالة الملحق", print: false), r => r.Annex is { } annex ? SupervisionRules.Name(annex.Status) : null)
            ]);
        }

        private static decimal? PercentOf(decimal amount, decimal value) => amount == 0 || value <= 0 ? null : Math.Round(amount * 100 / value, 2, MidpointRounding.AwayFromZero);
    }
}
