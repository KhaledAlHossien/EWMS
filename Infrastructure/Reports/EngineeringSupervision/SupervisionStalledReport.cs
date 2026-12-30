using Application.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.DTOs.Response.Reports;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Dashboards;
using Application.Interfaces.Reports;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Ct = Application.DTOs.Response.Reports.ReportColumnType;
using static Application.Features.Reports.ReportFilters;

namespace Infrastructure.Reports.EngineeringSupervision
{
    /// <summary>أين تقف المعاملات وعند من ومنذ متى: قائمة لوحة التعاقد نفسها</summary>
    public class SupervisionStalledReport : SupervisionReport
    {
        private const string Step = "step", All = "all";

        private readonly SupervisionWaitingSupport _waiting;

        public SupervisionStalledReport(DataContext db, SupervisionWaitingSupport waiting) : base(db) => _waiting = waiting;

        public override string Key => "supervision-stalled";
        public override string Title => "المعاملات المتعثرة";
        public override string Description => "عمليات التعاقد والعقود والوثائق التي تجاوزت مهلة خطوتها: عند من تقف ومنذ كم يوم";
        public override string Permission => "ExportSupervisionStalledReport";

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            var filters = await ScopeFiltersAsync(viewer, ct);
            filters.Add(EnumFilter(Step, "الخطوة", SupervisionRules.Name, SupervisionWaitingRules.Steps));
            filters.Add(Select(All, "ضمن المهلة أيضاً", YesOnly("كل ما ينتظر، ولو لم يتأخر")));
            return filters;
        }

        public override async Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var (f, now, branch) = (run.Filters, DateTime.Now, BranchOf(run));
            var waiting = await _waiting.AllAsync(branch, f.Int(Project), now);
            if (f.Int(Step) is int step) waiting = waiting.Where(w => (int)w.Step == step).ToList();
            if (f.Int(All) != 1) waiting = await _waiting.LateAsync(waiting, now);
            var rows = run.Strict && waiting.Count > run.Limit ? [] : await _waiting.CompleteAsync(waiting.Take(run.Limit).ToList(), now);
            return Build(run, rows, waiting.Count,
            [
                new(Col("الفرع"), r => r.BranchName, branch == null),
                new(Col("النوع"), r => SupervisionRules.Name((SupervisionEntityType)r.EntityType)),
                new(Col("الرقم"), r => r.Number),
                new(Col("المعاملة"), r => r.Title),
                new(Col("كود المشروع"), r => r.ProjectCode),
                new(Col("المشروع", print: false), r => r.ProjectName),
                new(Col("المقاول", print: false), r => r.ContractorName),
                new(Col("الخطوة"), r => r.StepName),
                new(Col("عند من"), Responsible),
                new(Col("الوثيقة"), r => r.DocumentId == null || r.EntityType == (int)SupervisionEntityType.Document ? null : $"{r.DocumentKindName} {r.DocumentNumber}"),
                new(Col("منذ", Ct.Date), r => r.Since.Date),
                new(Col("أيام الانتظار", Ct.Number), r => r.Days),
                new(Col("المهلة (يوم)", Ct.Number, print: false), r => r.TargetDays),
                new(Col("التأخر عن المهلة (يوم)", Ct.Number), r => r.IsLate ? r.Days - r.TargetDays : null)
            ]);
        }

        /// <summary>«رئيس الفرع: فلان»؛ وخطوة لا يملك أحد صلاحيتها تُكتب كذلك، فهي سبب تعثرها</summary>
        private static string Responsible(SupervisionWaitingDto w)
        {
            if (w.ResponsibleTotal == 0) return "لا أحد في الفرع يملك صلاحية هذه الخطوة";
            var names = string.Join("؛ ", w.Responsible.GroupBy(p => p.Capacity).Select(g => (g.Key == null ? string.Empty : $"{g.Key}: ") + string.Join("، ", g.Select(p => p.Name))));
            return w.ResponsibleTotal > w.Responsible.Count ? $"{names} و{w.ResponsibleTotal - w.Responsible.Count} غيرهم" : names;
        }
    }
}
