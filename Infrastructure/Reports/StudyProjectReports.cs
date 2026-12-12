using Application.Common;
using Application.DTOs.Response;
using Application.Features.CentralStudies;
using Application.Interfaces;
using Domain.Entities.CentralStudiesBranch;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using static Application.Features.Reports.ReportFilters;
using static Infrastructure.Reports.StudyReportData;
using Ct = Application.DTOs.Response.ReportColumnType;

namespace Infrastructure.Reports
{
    /// <summary>
    /// حدّ تقارير المشاريع = حدّ رؤية المشروع كاملاً (ProjectScope.Full): مشاريع فرعه لمن يملك ViewFullStudyProject (ومدير النظام)،
    /// وإلا المشاريع التي يديرها فقط. تقرير المراحل يضيف مراحل قسمه لمن يملك ViewDepartmentStudyTasks.
    /// </summary>
    internal static class StudyProjectScope
    {
        public static bool SeesAll(Viewer viewer) => viewer.IsSuperAdmin || viewer.Has(StudyPermissions.ViewFullProject);

        public static IQueryable<StudyProject> Projects(DataContext db, Viewer viewer)
        {
            var limit = Limit(viewer);
            var all = SeesAll(viewer);
            var me = viewer.Id;
            return db.StudyProjects.AsNoTracking()
                .Where(p => (limit == null || p.BranchId == limit) && (all || p.ManagerUserId == me));
        }

        public static IQueryable<StudyProject> Filter(IQueryable<StudyProject> query, ReportFilterValues f)
        {
            if (f.Int("branch") is int branch) query = query.Where(p => p.BranchId == branch);
            if (f.Int(StudyBranchKey) is int studyBranch) query = query.Where(p => p.Request.StudyBranchId == studyBranch);
            if (f.Text(Governorate) is string governorate) query = query.Where(p => p.Request.GovernorateCode == governorate);
            if (f.Int(WorkType) is int workType) query = query.Where(p => (int)p.Request.WorkType == workType);
            return query;
        }
    }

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
            if (StudyProjectScope.SeesAll(viewer)) filters.Add(Text(Manager, "مدير المشروع", "جزء من الاسم"));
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
                    p.Id, p.Code, p.Name, StudyBranch = p.Request.StudyBranch.Name, p.Request.StudyBranch.Track, Manager = p.Manager != null ? p.Manager.FullName : p.ExternalManagerName ?? "",
                    p.Status, p.QualityPhase, p.PlannedStartDate, p.PlannedEndDate, p.ActualStartDate, p.ActualEndDate
                }).ToListAsync(ct);
            var ids = query.Select(p => p.Id);
            var stages = (await Db.ProjectStages.AsNoTracking()
                    .Where(s => ids.Contains(s.ProjectId) && s.LinkedDocument == StudyLinkedDocument.None)
                    .Select(s => new { s.Id, s.ProjectId, s.Status, s.Weight }).ToListAsync(ct))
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
                var progress = p.Status == StudyProjectStatus.Completed ? 100m : StudyRules.Weighted(projectStages.Select(s =>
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
                Col("الكود"), Col("المشروع"), Col("فرع الدراسة"), Col("المسار", print: false), Col("مدير المشروع"), Col("الحالة"),
                Col("الخطوة"), Col("الإنجاز %", Ct.Decimal), Col("مراحل العمل", Ct.Number, print: false), Col("مراحل مغلقة", Ct.Number, print: false),
                Col("المهام", Ct.Number, sum: true), Col("مهام منجزة", Ct.Number, sum: true), Col("مهام متأخرة", Ct.Number, sum: true),
                Col("البداية المخططة", Ct.Date, print: false), Col("النهاية المخططة", Ct.Date), Col("البداية الفعلية", Ct.Date, print: false),
                Col("النهاية الفعلية", Ct.Date), Col("التأخر (يوم)", Ct.Number)
            ];
            return Slice(columns, rows, run);
        }
    }

    /// <summary>
    /// مراحل العمل المتأخرة: مرحلة لم تُغلق وتجاوزت نهايتها المخططة، في مشروع جارٍ — مع قسمها المسؤول وإنجازها ومهامها المتأخرة.
    /// الحد: مراحل المشاريع التي يراها كاملة، ومراحل قسمه لمن يملك ViewDepartmentStudyTasks.
    /// </summary>
    public class StudyLateStagesReport : ReportBase
    {
        public StudyLateStagesReport(DataContext db) : base(db) { }

        public override string Key => "study-late-stages";
        public override string Title => "مراحل المشاريع المتأخرة";
        public override string Group => "فرع الدراسات";
        public override string Description => "مراحل العمل التي تجاوزت تاريخ نهايتها المخطط ولم تُغلق، بالقسم المسؤول ونسبة الإنجاز والمهام المتأخرة";
        public override string Permission => "ExportStudyLateStagesReport";
        public override bool Landscape => true;

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            var limit = Limit(viewer);
            if (limit == 0) return [];
            var filters = await BranchFiltersAsync(Db, viewer, ct);
            if (StudyProjectScope.SeesAll(viewer))
            {
                var departments = await Db.Departments.AsNoTracking().Where(d => limit == null || d.BranchId == limit).OrderBy(d => d.Name)
                    .Select(d => new ReportOptionDto(d.Id.ToString(), limit == null ? d.Name + " — " + d.Branch.Name : d.Name, limit == null ? d.BranchId.ToString() : null))
                    .ToListAsync(ct);
                filters.Add(Select(Department, "القسم المسؤول", departments, dependsOn: limit == null ? Branch : null));
            }
            return filters;
        }

        public override async Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var f = run.Filters;
            var viewer = run.Viewer;
            var limit = Limit(viewer);
            var all = StudyProjectScope.SeesAll(viewer);
            var me = viewer.Id;
            int? myDepartment = viewer.Has(StudyPermissions.ViewDepartmentTasks) ? viewer.User.DepartmentId : null;
            var today = DateTime.Today;

            var projects = StudyProjectScope.Filter(Db.StudyProjects.AsNoTracking()
                .Where(p => limit == null || p.BranchId == limit), f);
            var projectIds = projects.Select(p => p.Id);
            var query = Db.ProjectStages.AsNoTracking()
                .Where(s => projectIds.Contains(s.ProjectId)
                    && (all || s.Project.ManagerUserId == me || (myDepartment != null && s.ResponsibleDepartmentId == myDepartment))
                    && s.Project.Status == StudyProjectStatus.Running
                    && s.LinkedDocument == StudyLinkedDocument.None && s.Status != StudyStageStatus.Closed
                    && s.PlannedEndDate != null && s.PlannedEndDate < today);
            if (f.Int(Department) is int department) query = query.Where(s => s.ResponsibleDepartmentId == department);

            var stages = await query
                .OrderBy(s => s.PlannedEndDate).ThenBy(s => s.Project.Code)
                .Select(s => new
                {
                    s.Id, s.Project.Code, Project = s.Project.Name, s.Name, s.IsQualityControl,
                    Department = s.ResponsibleDepartment != null ? s.ResponsibleDepartment.Name : null,
                    s.Status, s.PlannedStartDate, PlannedEnd = s.PlannedEndDate!.Value
                }).ToListAsync(ct);
            var stageIds = query.Select(s => s.Id);
            var tasks = (await Db.StageTasks.AsNoTracking().Where(t => stageIds.Contains(t.StageId))
                    .Select(t => new { t.StageId, t.Progress, t.Weight, t.Status, t.PlannedEndDate }).ToListAsync(ct))
                .ToLookup(t => t.StageId);

            var rows = stages.Select(s =>
            {
                var stageTasks = tasks[s.Id].ToList();
                return new object?[]
                {
                    s.Code, s.Project, s.Name + (s.IsQualityControl ? " (ضبط الجودة)" : ""), s.Department ?? "—", StudyRules.Name(s.Status),
                    s.PlannedStartDate?.Date, s.PlannedEnd.Date, (today - s.PlannedEnd.Date).Days,
                    Math.Round(StudyRules.Weighted(stageTasks.Select(t => (t.Progress, t.Weight))), 1),
                    stageTasks.Count, stageTasks.Count(t => t.Status == StudyTaskStatus.Done),
                    stageTasks.Count(t => t.Status != StudyTaskStatus.Done && t.PlannedEndDate != null && t.PlannedEndDate.Value.Date < today)
                };
            }).ToList();

            ReportColumnDto[] columns =
            [
                Col("كود المشروع"), Col("المشروع"), Col("المرحلة"), Col("القسم المسؤول"), Col("حالة المرحلة"),
                Col("البداية المخططة", Ct.Date, print: false), Col("النهاية المخططة", Ct.Date), Col("التأخر (يوم)", Ct.Number),
                Col("الإنجاز %", Ct.Decimal), Col("المهام", Ct.Number, sum: true), Col("منجزة", Ct.Number, sum: true), Col("مهام متأخرة", Ct.Number, sum: true)
            ];
            return Slice(columns, rows, run);
        }
    }
}
