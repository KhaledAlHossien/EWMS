using Application.Common;
using Application.DTOs.Response.Reports;
using Application.Features.CentralStudies;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Features.EngineeringSupervision.FollowUp;
using Application.Interfaces.EngineeringSupervision;
using Application.Interfaces.Reports;
using Domain.Enums.CentralStudiesBranch;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Ct = Application.DTOs.Response.Reports.ReportColumnType;
using static Application.Features.Reports.ReportFilters;

namespace Infrastructure.Reports.EngineeringSupervision
{
    /// <summary>مشاريع الإشراف بعقودها وإنجازها وتأخرها، بحساب صفحة المشروع نفسه</summary>
    public class SupervisionProjectsReport : SupervisionReport
    {
        private const string Governorate = "governorate", WorkType = "workType", Executing = "executing";

        private readonly ISupervisionFollowUpService _followUp;

        public SupervisionProjectsReport(DataContext db, ISupervisionFollowUpService followUp) : base(db) => _followUp = followUp;

        public override string Key => "supervision-projects";
        public override string Title => "حالة مشاريع الإشراف";
        public override string Description => "المشاريع بجهاتها وفروعها المنفّذة وقيمة عقودها ونسبة إنجازها، والمتأخر من عقودها وملاحظاتها المفتوحة";
        public override string Permission => "ExportSupervisionProjectsReport";

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            var limit = Limit(viewer);
            var filters = (await ScopeFiltersAsync(viewer, ct)).Where(f => f.Key == Branch).ToList();
            filters.Add(EnumFilter<SupervisionProjectStatus>(Status, "حالة المشروع", SupervisionRules.Name));
            filters.Add(EnumFilter<StudyWorkType>(WorkType, "نوع العمل", StudyRules.Name));
            filters.Add(Select(Governorate, "المحافظة", Governorates.All.Select(g => new ReportOptionDto(g.Code, g.NameAr))));
            filters.Add(Select(Executing, "الفرع المنفّذ", await Db.SupervisionExecutingBranches.AsNoTracking().Where(b => limit == null || b.BranchId == limit).OrderBy(b => b.Name)
                .Select(b => new ReportOptionDto(b.Id.ToString(), b.Name, limit == null ? b.BranchId.ToString() : null)).ToListAsync(ct), dependsOn: limit == null ? Branch : null));
            return filters;
        }

        public override async Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var (f, branch, now) = (run.Filters, BranchOf(run), DateTime.Now);
            var query = Db.SupervisionProjects.AsNoTracking().Where(p => branch == null || p.BranchId == branch);
            if (f.Int(Status) is int status) query = query.Where(p => (int)p.Status == status);
            if (f.Int(WorkType) is int workType) query = query.Where(p => (int)p.WorkType == workType);
            if (f.Text(Governorate) is string governorate) query = query.Where(p => p.GovernorateCode == governorate);
            if (f.Int(Executing) is int executing) query = query.Where(p => p.ExecutingBranchId == executing);

            var (rows, total) = await RowsAsync(query.OrderBy(p => p.Status).ThenBy(p => p.Code).ThenBy(p => p.Id).Select(p => p.Id), run,
                ids => Db.SupervisionProjects.AsNoTracking().Where(p => ids.Contains(p.Id)).Select(p => new
                {
                    p.Id, p.Code, p.Name, p.OwnerName, p.SubOwnerName, p.GovernorateCode, p.WorkType, p.Status, p.ExecutionOrderNumber, p.ExecutionOrderDate, BranchName = p.Branch.Name,
                    ExecutingBranchName = p.ExecutingBranch.Name, FollowerName = p.Follower == null ? null : p.Follower.FullName
                }), p => p.Id, ct);
            var contracts = (await ForAsync(rows.Select(p => p.Id), ids => _followUp.GetForProjectsAsync(ids, now))).ToLookup(c => c.ProjectId);

            return Build(run, rows.Select(p => new
            {
                P = p, F = SupervisionFollowUpRules.Project(contracts[p.Id], run.Viewer, now.Date),
                Contracts = contracts[p.Id].Where(c => SupervisionDocumentRules.IsSigned(c.Status) && SupervisionRules.CountsAsContracted(c.Status)).ToList()
            }).ToList(), total,
            [
                new(Col("الفرع"), r => r.P.BranchName, branch == null),
                new(Col("الكود"), r => r.P.Code),
                new(Col("المشروع"), r => r.P.Name),
                new(Col("المحافظة"), r => Governorates.NameOf(r.P.GovernorateCode)),
                new(Col("الجهة المالكة"), r => r.P.SubOwnerName == null ? r.P.OwnerName : $"{r.P.OwnerName} — {r.P.SubOwnerName}"),
                new(Col("نوع العمل", print: false), r => StudyRules.Name(r.P.WorkType)),
                new(Col("الفرع المنفّذ"), r => r.P.ExecutingBranchName),
                new(Col("متابع المشروع"), r => r.P.FollowerName),
                new(Col("أمر التنفيذ", print: false), r => r.P.ExecutionOrderNumber),
                new(Col("تاريخ الأمر", Ct.Date, print: false), r => r.P.ExecutionOrderDate),
                new(Col("الحالة"), r => SupervisionRules.Name(r.P.Status)),
                new(Col("العقود الموقّعة", Ct.Number, sum: true), r => r.Contracts.Count),
                new(Col("قيمة العقود (ل.س)", Ct.Money, sum: true), r => Total(r.Contracts, SupervisionCurrency.Syp)),
                new(Col("قيمة العقود (دولار)", Ct.Money, sum: true), r => Total(r.Contracts, SupervisionCurrency.Usd)),
                new(Col("الإنجاز %", Ct.Decimal), r => r.F.ProgressPercent),
                new(Col("عقود متأخرة", Ct.Number, sum: true), r => r.F.DelayedContracts),
                new(Col("أطول تأخر (يوم)", Ct.Number), r => r.F.DelayDays > 0 ? r.F.DelayDays : null),
                new(Col("آخر زيارة", Ct.Date, print: false), r => r.F.LastVisitAt?.Date),
                new(Col("ملاحظات مفتوحة", Ct.Number, print: false, sum: true), r => r.F.OpenFindings),
                new(Col("ملاحظات متأخرة", Ct.Number, print: false, sum: true), r => r.F.OverdueFindings)
            ]);
        }

        private static decimal? Total(IEnumerable<SupervisionContractFollowUpRow> contracts, SupervisionCurrency currency)
        {
            var values = contracts.Where(c => c.Currency == currency).Select(c => c.Value).ToList();
            return values.Count == 0 ? null : values.Sum();
        }
    }
}
