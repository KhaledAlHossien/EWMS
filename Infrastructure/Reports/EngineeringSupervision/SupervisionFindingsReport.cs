using Application.Common;
using Application.DTOs.Response.Reports;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Findings;
using Application.Interfaces.Reports;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Ct = Application.DTOs.Response.Reports.ReportColumnType;
using static Application.Features.Reports.ReportFilters;

namespace Infrastructure.Reports.EngineeringSupervision
{
    /// <summary>ملاحظات الزيارات وتقارير الجودة: ما فُتح ومتى أُغلق وما تجاوز موعد معالجته</summary>
    public class SupervisionFindingsReport : SupervisionReport
    {
        private const string Priority = "priority", Overdue = "overdue";

        public SupervisionFindingsReport(DataContext db) : base(db) { }

        public override string Key => "supervision-findings";
        public override string Title => "ملاحظات الإشراف ومعالجتها";
        public override string Description => "الملاحظات بأولويتها وجهتها المسؤولة وموعد معالجتها، والمتأخر منها ومدة إغلاقها";
        public override string Permission => "ExportSupervisionFindingsReport";

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            List<ReportFilterDto> filters = [.. Between("فُتحت"), .. await ScopeFiltersAsync(viewer, ct)];
            filters.Add(await ContractorFilterAsync(viewer, ct));
            filters.Add(EnumFilter<SupervisionFindingStatus>(Status, "الحالة", SupervisionRules.Name));
            filters.Add(EnumFilter<SupervisionFindingPriority>(Priority, "الأولوية", SupervisionRules.Name));
            filters.Add(Select(Overdue, "المتأخرة فقط", YesOnly("تجاوزت موعد معالجتها")));
            return filters;
        }

        public override async Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var (f, branch, today) = (run.Filters, BranchOf(run), DateTime.Today);
            var query = Db.SupervisionFindings.AsNoTracking().Where(x => branch == null || x.Contract.Project.BranchId == branch);
            if (f.Date(From) is DateTime from) query = query.Where(x => (x.OpenedIn.Visit!.VisitedAt ?? x.OpenedIn.DocumentDate) >= from);
            if (f.EndOfDay(To) is DateTime to) query = query.Where(x => (x.OpenedIn.Visit!.VisitedAt ?? x.OpenedIn.DocumentDate) <= to);
            if (f.Int(Project) is int project) query = query.Where(x => x.Contract.ProjectId == project);
            if (f.Int(Contractor) is int contractor) query = query.Where(x => x.Contract.ContractorId == contractor);
            if (f.Int(Status) is int status) query = query.Where(x => (int)x.Status == status);
            if (f.Int(Priority) is int priority) query = query.Where(x => (int)x.Priority == priority);
            if (f.Int(Overdue) == 1) query = query.Where(x => x.Status == SupervisionFindingStatus.Open && x.DueDate < today);

            // المفتوحة أولاً بترتيب موعدها، كصفحتها
            var (rows, total) = await RowsAsync(query.OrderBy(x => x.Status).ThenBy(x => x.DueDate == null).ThenBy(x => x.DueDate).ThenByDescending(x => x.Id).Select(x => x.Id), run,
                ids => Db.SupervisionFindings.AsNoTracking().Where(x => ids.Contains(x.Id)).Select(x => new
                {
                    x.Id, x.RefNumber, x.Description, x.Location, x.Priority, x.Status, x.CorrectiveAction, x.ResponsibleParty, x.DueDate,
                    OpenedAt = x.OpenedIn.Visit!.VisitedAt ?? x.OpenedIn.DocumentDate, OpenedNumber = x.OpenedIn.Number,
                    ClosedAt = x.ClosedIn == null ? (DateTime?)null : x.ClosedIn.Visit!.VisitedAt ?? x.ClosedIn.DocumentDate, ClosedNumber = x.ClosedIn == null ? null : x.ClosedIn.Number,
                    BranchName = x.Contract.Project.Branch.Name, ProjectCode = x.Contract.Project.Code, ContractNumber = x.Contract.Number, ContractorName = x.Contract.Contractor.Name
                }), x => x.Id, ct);
            var followUps = (await ForAsync(rows.Select(x => x.Id), ids => Db.SupervisionFindingFollowUps.Where(u => ids.Contains(u.FindingId)).GroupBy(u => u.FindingId)
                .Select(g => new { g.Key, Count = g.Count() }), ct)).ToDictionary(g => g.Key, g => g.Count);

            return Build(run, rows, total,
            [
                new(Col("الفرع"), r => r.BranchName, branch == null),
                new(Col("كود المشروع"), r => r.ProjectCode),
                new(Col("رقم العقد"), r => r.ContractNumber),
                new(Col("المقاول"), r => r.ContractorName),
                new(Col("رقم الملاحظة", Ct.Number), r => r.RefNumber),
                new(Col("الملاحظة"), r => r.Description),
                new(Col("المكان", print: false), r => r.Location),
                new(Col("الأولوية"), r => SupervisionRules.Name(r.Priority)),
                new(Col("الإجراء التصحيحي", print: false), r => r.CorrectiveAction),
                new(Col("الجهة المسؤولة"), r => r.ResponsibleParty),
                new(Col("فُتحت في", Ct.Date), r => r.OpenedAt.Date),
                new(Col("وثيقة فتحها", print: false), r => r.OpenedNumber),
                new(Col("موعد المعالجة", Ct.Date), r => r.DueDate),
                new(Col("التأخر (يوم)", Ct.Number), r => SupervisionFindingRules.IsOverdue(r.Status, r.DueDate, today) ? (today - r.DueDate!.Value.Date).Days : null),
                new(Col("مرات المتابعة", Ct.Number, print: false), r => followUps.GetValueOrDefault(r.Id)),
                new(Col("الحالة"), r => SupervisionRules.Name(r.Status)),
                new(Col("أُغلقت في", Ct.Date), r => r.ClosedAt?.Date),
                new(Col("وثيقة إغلاقها", print: false), r => r.ClosedNumber),
                new(Col("عمرها أو مدة إغلاقها (يوم)", Ct.Number, print: false), r => Math.Max(0, ((r.ClosedAt ?? today).Date - r.OpenedAt.Date).Days))
            ]);
        }
    }
}
