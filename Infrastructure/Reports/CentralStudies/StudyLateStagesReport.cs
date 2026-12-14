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
                    s.Id,
                    s.Project.Code,
                    Project = s.Project.Name,
                    s.Name,
                    s.IsQualityControl,
                    Department = s.ResponsibleDepartment != null ? s.ResponsibleDepartment.Name : null,
                    s.Status,
                    s.PlannedStartDate,
                    PlannedEnd = s.PlannedEndDate!.Value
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
