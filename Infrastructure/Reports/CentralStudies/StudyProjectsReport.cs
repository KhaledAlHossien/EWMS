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
    /// <summary>حالة مشاريع الدراسات: الخطوة ونسبة الإنجاز المحسوبة والتواريخ والانحراف عن النهاية المخططة</summary>
    public class StudyProjectsReport : ReportBase
    {
        private const string Status = "status", Phase = "phase", Late = "late", Manager = "manager";

        public StudyProjectsReport(DataContext db) : base(db) { }

        public override string Key => "study-projects";
        public override string Title => "حالة مشاريع الدراسات";
        public override string Group => "فرع الدراسات";
        public override string Description => "المشاريع بحالتها وخطوتها ونسبة إنجازها ومراحلها ومهامها، وتأخرها عن تاريخ النهاية المخطط";
        public override string Permission => "ExportStudyProjectsReport";
        public override bool Landscape => true;

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            if (Limit(viewer) == 0) return [];
            var filters = await BranchFiltersAsync(Db, viewer, ct);
            filters.Add(GovernorateFilter());
            filters.Add(WorkTypeFilter());
            filters.Add(Select(Status, "حالة المشروع", Enum.GetValues<StudyProjectStatus>().Select(s => new ReportOptionDto(((int)s).ToString(), StudyRules.Name(s)))));
            filters.Add(Select(Phase, "الخطوة", Enum.GetValues<StudyQualityPhase>().Select(s => new ReportOptionDto(((int)s).ToString(), StudyRules.Name(s)))));
            filters.Add(Select(Late, "المتأخرة فقط", YesOnly("تجاوزت النهاية المخططة")));
            if (StudyProjectScope.SeesAll(viewer)) filters.Add(Text(Manager, "منسق المشروع", "جزء من الاسم"));
            return filters;
        }

        public override async Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var f = run.Filters;
            var query = StudyProjectScope.Filter(StudyProjectScope.Projects(Db, run.Viewer), f);
            if (f.Int(Status) is int status) query = query.Where(p => (int)p.Status == status);
            if (f.Int(Phase) is int phase) query = query.Where(p => (int)p.QualityPhase == phase);
            if (Blank(f.Text(Manager)) is string manager) query = query.Where(p => (p.Manager != null ? p.Manager.FullName : p.ExternalManagerName!).Contains(manager));

            var projects = await query
                .OrderBy(p => p.Code)
                .Select(p => new
                {
                    p.Id,
                    p.Code,
                    p.Name,
                    StudyBranch = p.Request.StudyBranch.Name,
                    p.Request.StudyBranch.Track,
                    Manager = p.Manager != null ? p.Manager.FullName : p.ExternalManagerName ?? "",
                    p.Status,
                    p.QualityPhase,
                    p.PlannedStartDate,
                    p.PlannedEndDate,
                    p.ActualStartDate,
                    p.ActualEndDate
                }).ToListAsync(ct);
            var ids = query.Select(p => p.Id);
            var stages = (await Db.ProjectStages.AsNoTracking()
                    .Where(s => ids.Contains(s.ProjectId) && s.LinkedDocument == StudyLinkedDocument.None)
                    .Select(s => new { s.Id, s.ProjectId, s.Status, s.Weight, Current = s.ProjectVersion == s.Project.Version }).ToListAsync(ct))
                .ToLookup(s => s.ProjectId);
            var tasks = (await Db.StageTasks.AsNoTracking()
                    .Where(t => ids.Contains(t.Stage.ProjectId) && t.Stage.LinkedDocument == StudyLinkedDocument.None)
                    .Select(t => new { t.StageId, t.Progress, t.Weight, t.Status, t.PlannedEndDate }).ToListAsync(ct))
                .ToLookup(t => t.StageId);

            var today = DateTime.Today;
            var lateOnly = f.Int(Late) == 1;
            var rows = new List<object?[]>();
            foreach (var p in projects)
            {
                var projectStages = stages[p.Id].ToList();
                var projectTasks = projectStages.SelectMany(s => tasks[s.Id]).ToList();
                var progress = p.Status == StudyProjectStatus.Completed ? 100m : StudyRules.Weighted(projectStages.Where(s => s.Current).Select(s =>
                    (s.Status == StudyStageStatus.Closed ? 100m : StudyRules.Weighted(tasks[s.Id].Select(t => (t.Progress, t.Weight))), s.Weight)));
                // الانحراف: موجب = تأخر. المكتمل بتاريخ نهايته الفعلي، والجاري بتاريخ اليوم إن تجاوز النهاية المخططة
                int? delay = p.ActualEndDate is DateTime end ? (end.Date - p.PlannedEndDate.Date).Days
                    : p.Status is StudyProjectStatus.Running or StudyProjectStatus.Suspended && today > p.PlannedEndDate.Date
                        ? (today - p.PlannedEndDate.Date).Days : null;
                if (lateOnly && delay is not > 0) continue;
                var openLateTasks = projectTasks.Count(t => t.Status != StudyTaskStatus.Done && t.PlannedEndDate != null && t.PlannedEndDate.Value.Date < today);
                rows.Add([
                    p.Code, p.Name, p.StudyBranch, StudyRules.Name(p.Track), p.Manager, StudyRules.Name(p.Status),
                    p.Status == StudyProjectStatus.Completed ? "سُلِّم" : StudyRules.Name(p.QualityPhase), Math.Round(progress, 1),
                    projectStages.Count, projectStages.Count(s => s.Status == StudyStageStatus.Closed),
                    projectTasks.Count, projectTasks.Count(t => t.Status == StudyTaskStatus.Done), openLateTasks,
                    p.PlannedStartDate.Date, p.PlannedEndDate.Date, p.ActualStartDate?.Date, p.ActualEndDate?.Date, delay
                ]);
            }

            ReportColumnDto[] columns =
            [
                Col("الكود"), Col("المشروع"), Col("فرع الدراسة"), Col("المسار", print: false), Col("منسق المشروع"), Col("الحالة"),
                Col("الخطوة"), Col("الإنجاز %", Ct.Decimal), Col("مراحل العمل", Ct.Number, print: false), Col("مراحل مغلقة", Ct.Number, print: false),
                Col("المهام", Ct.Number, sum: true), Col("مهام منجزة", Ct.Number, sum: true), Col("مهام متأخرة", Ct.Number, sum: true),
                Col("البداية المخططة", Ct.Date, print: false), Col("النهاية المخططة", Ct.Date), Col("البداية الفعلية", Ct.Date, print: false),
                Col("النهاية الفعلية", Ct.Date), Col("التأخر (يوم)", Ct.Number)
            ];
            return Slice(columns, rows, run);
        }
    }
}
