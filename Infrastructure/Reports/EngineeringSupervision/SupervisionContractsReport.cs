using Application.Common;
using Application.DTOs.Response.Reports;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.FollowUp;
using Application.Interfaces.EngineeringSupervision;
using Application.Interfaces.Reports;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Ct = Application.DTOs.Response.Reports.ReportColumnType;
using static Application.Features.Reports.ReportFilters;

namespace Infrastructure.Reports.EngineeringSupervision
{
    /// <summary>العقود بمواعيدها وتأخرها وإنجازها، بحساب صفحة العقد نفسه</summary>
    public class SupervisionContractsReport : SupervisionReport
    {
        private const string Late = "late";

        private readonly ISupervisionFollowUpService _followUp;

        public SupervisionContractsReport(DataContext db, ISupervisionFollowUpService followUp) : base(db) => _followUp = followUp;

        public override string Key => "supervision-contracts";
        public override string Title => "سجل العقود ومتابعة تنفيذها";
        public override string Description => "العقود بقيمها ومواعيد توقيعها ومباشرتها وإنجازها التعاقدي، وتأخرها ونسبة إنجازها";
        public override string Permission => "ExportSupervisionContractsReport";

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            List<ReportFilterDto> filters = [.. Between("تاريخ العقد"), .. await ScopeFiltersAsync(viewer, ct)];
            filters.Add(await ContractorFilterAsync(viewer, ct));
            filters.Add(EnumFilter<SupervisionContractStatus>(Status, "الحالة", SupervisionRules.Name));
            filters.Add(Select(Late, "المتأخرة فقط", YesOnly("تجاوزت الإنجاز التعاقدي")));
            return filters;
        }

        public override async Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var (f, branch, now) = (run.Filters, BranchOf(run), DateTime.Now);
            var today = now.Date;
            var query = Db.SupervisionContracts.AsNoTracking().Where(c => branch == null || c.Project.BranchId == branch);
            if (f.Date(From) is DateTime from) query = query.Where(c => c.ContractDate >= from);
            if (f.EndOfDay(To) is DateTime to) query = query.Where(c => c.ContractDate <= to);
            if (f.Int(Project) is int project) query = query.Where(c => c.ProjectId == project);
            if (f.Int(Contractor) is int contractor) query = query.Where(c => c.ContractorId == contractor);
            if (f.Int(Status) is int status) query = query.Where(c => (int)c.Status == status);
            // كما يحسب التأخير SupervisionFollowUpRules: من المباشرة حتى الاستلام النهائي
            if (f.Int(Late) == 1)
                query = query.Where(c => c.Status >= SupervisionContractStatus.Running && c.Status <= SupervisionContractStatus.FinallyAccepted
                    && c.CommencementDate != null && c.CommencementDate.Value.AddDays(c.DurationDays + c.ExtensionDays) < (c.ActualEndDate ?? today));

            var (rows, total) = await RowsAsync(query.OrderByDescending(c => c.ContractDate ?? c.CreatedAt).ThenByDescending(c => c.Id).Select(c => c.Id), run,
                ids => Db.SupervisionContracts.AsNoTracking().Where(c => ids.Contains(c.Id)).Select(c => new
                {
                    c.Id, c.Number, c.Title, c.Status, c.Currency, c.Value, c.ChangesValue, c.ContractDate, c.CertifiedDate, c.CommencementDate, c.DurationDays, c.ExtensionDays,
                    c.ActualEndDate, c.WarrantyEnd,
                    ContractorName = c.Contractor.Name, ProjectCode = c.Project.Code, ProjectName = c.Project.Name, BranchName = c.Project.Branch.Name,
                    TenderNumber = c.Tender == null ? null : c.Tender.Number
                }), c => c.Id, ct);
            var followUps = (await ForAsync(rows.Select(c => c.Id), ids => _followUp.GetForContractsAsync(ids, now))).ToDictionary(r => r.ContractId);

            return Build(run, rows.Select(c => new { C = c, F = SupervisionFollowUpRules.Contract(followUps[c.Id], run.Viewer, today) }).ToList(), total,
            [
                new(Col("الفرع"), r => r.C.BranchName, branch == null),
                new(Col("رقم العقد"), r => r.C.Number),
                new(Col("موضوع العقد"), r => r.C.Title),
                new(Col("كود المشروع"), r => r.C.ProjectCode),
                new(Col("المشروع", print: false), r => r.C.ProjectName),
                new(Col("المقاول"), r => r.C.ContractorName),
                new(Col("رقم العملية", print: false), r => r.C.TenderNumber),
                new(Col("الحالة"), r => SupervisionRules.Name(r.C.Status)),
                new(Col("القيمة الأصلية (ل.س)", Ct.Money, sum: true), r => In(SupervisionCurrency.Syp, r.C.Currency, r.C.Value)),
                new(Col("القيمة الأصلية (دولار)", Ct.Money, sum: true), r => In(SupervisionCurrency.Usd, r.C.Currency, r.C.Value)),
                new(Col("أوامر التغيير (ل.س)", Ct.Money, print: false, sum: true), r => In(SupervisionCurrency.Syp, r.C.Currency, r.C.ChangesValue)),
                new(Col("أوامر التغيير (دولار)", Ct.Money, print: false, sum: true), r => In(SupervisionCurrency.Usd, r.C.Currency, r.C.ChangesValue)),
                new(Col("تاريخ العقد", Ct.Date), r => r.C.ContractDate),
                new(Col("التصديق", Ct.Date, print: false), r => r.C.CertifiedDate),
                new(Col("المباشرة", Ct.Date), r => r.C.CommencementDate),
                new(Col("المدة (يوم)", Ct.Number, print: false), r => r.C.DurationDays),
                new(Col("التمديد (يوم)", Ct.Number, print: false), r => r.C.ExtensionDays == 0 ? null : r.C.ExtensionDays),
                new(Col("الإنجاز التعاقدي", Ct.Date), r => SupervisionRules.PlannedEnd(r.C.CommencementDate, r.C.DurationDays + r.C.ExtensionDays)),
                new(Col("الانتهاء الفعلي", Ct.Date, print: false), r => r.C.ActualEndDate),
                new(Col("التأخر (يوم)", Ct.Number), r => r.F.DelayDays > 0 ? r.F.DelayDays : null),
                new(Col("المنقضي من المدة %", Ct.Number, print: false), r => r.F.ElapsedPercent),
                new(Col("الإنجاز %", Ct.Decimal), r => r.F.ProgressPercent),
                new(Col("مصدر الإنجاز", print: false), r => r.F.ProgressPercent == null ? null : r.F.ProgressIsMeasured ? "محسوب من الكميات" : "مقدّر"),
                new(Col("آخر زيارة", Ct.Date, print: false), r => r.F.LastVisitAt?.Date),
                new(Col("ملاحظات مفتوحة", Ct.Number, print: false, sum: true), r => r.F.OpenFindings),
                new(Col("نهاية الضمان", Ct.Date, print: false), r => r.C.WarrantyEnd)
            ]);
        }
    }
}
