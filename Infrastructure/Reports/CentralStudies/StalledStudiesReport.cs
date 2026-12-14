using Application.Common;
using Application.DTOs.Response.Reports;
using Application.Features.CentralStudies;
using Application.Interfaces.Reports;
using Domain.Enums.CentralStudiesBranch;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Ct = Application.DTOs.Response.Reports.ReportColumnType;
using static Application.Features.Reports.ReportFilters;
using static Infrastructure.Reports.CentralStudies.StudyReportData;

namespace Infrastructure.Reports.CentralStudies
{
    /// <summary>
    /// الدراسات المتوقفة: كل دراسة لم تنتهِ ولم يُسجَّل في سجلها نشاط منذ N يوماً، مع خطوتها ومن يُنتظر منه الإجراء
    /// (صفة الموقّع إن كان المستند ينتظر توقيعاً). حدّ صفحات الدراسات.
    /// </summary>
    public class StalledStudiesReport : ReportBase
    {
        private const string Days = "days";
        private const int DefaultDays = 14;

        public StalledStudiesReport(DataContext db) : base(db) { }

        public override string Key => "study-stalled";
        public override string Title => "الدراسات المتوقفة";
        public override string Group => "فرع الدراسات";
        public override string Description => "الدراسات الجارية التي لم يُسجَّل فيها أي نشاط منذ عدد من الأيام (14 افتراضياً): خطوتها ومن يُنتظر منه الإجراء";
        public override string Permission => "ExportStalledStudiesReport";
        public override bool Landscape => true;

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            if (Limit(viewer) == 0) return [];
            var filters = new List<ReportFilterDto> { Number(Days, "بلا نشاط منذ (يوم)", $"{DefaultDays} إن تُرك فارغاً") };
            filters.AddRange(await BranchFiltersAsync(Db, viewer, ct));
            filters.Add(GovernorateFilter());
            filters.Add(WorkTypeFilter());
            filters.Add(Select(Step, "الخطوة الحالية", Steps.Where(s => s.Step is not (ChainStep.Completed or ChainStep.Cancelled))
                .Select(s => new ReportOptionDto(((int)s.Step).ToString(), s.Name))));
            return filters;
        }

        public override async Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var f = run.Filters;
            var days = f.Int(Days) ?? DefaultDays;
            var requests = Apply(Requests(Db, run.Viewer), f)
                .Where(r => r.Status != StudyDocumentStatus.Cancelled
                    && (r.Project == null || r.Project.Status == StudyProjectStatus.Running || r.Project.Status == StudyProjectStatus.Suspended));
            if (f.Int(Step) is int step) requests = WhereStep(requests, (ChainStep)step);

            var heads = await requests.Select(r => new
            {
                r.Id,
                r.RequestNumber,
                r.IsVerbal,
                r.MainBeneficiary,
                StudyBranch = r.StudyBranch.Name,
                r.CreatedAt,
                r.UpdatedAt,
                ProjectCode = r.Project != null ? r.Project.Code : r.Assignment != null ? r.Assignment.ProjectCode : null
            }).ToListAsync(ct);
            var chains = (await Chains(requests).ToListAsync(ct)).ToDictionary(c => c.RequestId);
            var ids = requests.Select(r => r.Id);
            var lastActivity = await Db.StudyActivityLogs.AsNoTracking().Where(l => ids.Contains(l.RequestId))
                .GroupBy(l => l.RequestId).Select(g => new { g.Key, Last = g.Max(l => l.CreatedAt) })
                .ToDictionaryAsync(x => x.Key, x => x.Last, ct);
            var waiting = CurrentlyWaiting(await Signs(Db, requests).ToListAsync(ct))
                .GroupBy(s => s.RequestId).ToDictionary(g => g.Key, g => g.OrderByDescending(s => s.Owner).First());

            var rows = new List<(int Idle, object?[] Row)>();
            foreach (var r in heads)
            {
                var chain = chains[r.Id];
                if (chain.Ended) continue;
                // آخر نشاط: آخر سطر في سجل الدراسة، وإلا آخر تعديل للطلب (أوقات الدراسات محلية)
                var localLast = lastActivity.TryGetValue(r.Id, out var l) ? l : r.UpdatedAt ?? r.CreatedAt;
                var idle = DaysSince(localLast);
                if (idle < days) continue;
                var awaiting = waiting.TryGetValue(r.Id, out var sign)
                    ? $"توقيع {StudyRules.Name(sign.Role)} على {Name(sign.Owner)}"
                    : chain.NextAction ?? "—";
                rows.Add((idle, [
                    r.IsVerbal ? r.RequestNumber + " (شفهي)" : r.RequestNumber, r.ProjectCode, r.MainBeneficiary, r.StudyBranch,
                    chain.StepText, awaiting, localLast.Date, idle
                ]));
            }

            ReportColumnDto[] columns =
            [
                Col("رقم الطلب"), Col("كود المشروع"), Col("الجهة المستفيدة"), Col("فرع الدراسة"),
                Col("الخطوة الحالية"), Col("بانتظار"), Col("آخر نشاط", Ct.Date), Col("أيام بلا نشاط", Ct.Number)
            ];
            return Slice(columns, rows.OrderByDescending(x => x.Idle).Select(x => x.Row).ToList(), run);
        }
    }
}
