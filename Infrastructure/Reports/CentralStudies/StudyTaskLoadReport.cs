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
    /// حِمل مهام المراحل: المهام المسندة إلى كل قسم أو مكتب أو موظف، بحالاتها والمتأخر منها ومتوسط إنجازها، في مشاريع الحد.
    /// الحد: مشاريع الفرع لمن يرى المشروع كاملاً، والمشاريع التي يديرها، ومهام قسمه لمن يملك ViewDepartmentStudyTasks.
    /// القسم: المهمة المسندة إلى مكتب تُنسب إلى قسم المكتب، والمسندة إلى موظف إلى قسمه الحالي.
    /// </summary>
    public class StudyTaskLoadReport : ReportBase
    {
        private const string By = "by", ProjectStatus = "projectStatus";

        public StudyTaskLoadReport(DataContext db) : base(db) { }

        public override string Key => "study-task-load";
        public override string Title => "حِمل مهام المشاريع";
        public override string Group => "فرع الدراسات";
        public override string Description => "مهام مراحل المشاريع لكل قسم أو مكتب أو موظف: عددها وحالاتها والمتأخر منها ومتوسط إنجازها وعدد المشاريع";
        public override string Permission => "ExportStudyTaskLoadReport";

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            if (Limit(viewer) == 0) return [];
            var filters = new List<ReportFilterDto>
            {
                Select(By, "التجميع حسب", [new("1", "القسم"), new("2", "المكتب"), new("3", "الموظف")], @default: "1", hint: "القسم إن تُرك فارغاً")
            };
            filters.AddRange(await BranchFiltersAsync(Db, viewer, ct));
            filters.Add(Select(ProjectStatus, "حالة المشروع", Enum.GetValues<StudyProjectStatus>().Select(s => new ReportOptionDto(((int)s).ToString(), StudyRules.Name(s))),
                hint: "الجارية إن تُرك فارغاً"));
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
            var status = (StudyProjectStatus)(f.Int(ProjectStatus) ?? (int)StudyProjectStatus.Running);

            var projectIds = StudyProjectScope.Filter(Db.StudyProjects.AsNoTracking().Where(p => (limit == null || p.BranchId == limit) && p.Status == status), f)
                .Select(p => p.Id);
            var tasks = await Db.StageTasks.AsNoTracking()
                .Where(t => projectIds.Contains(t.Stage.ProjectId))
                .Select(t => new
                {
                    t.Stage.ProjectId,
                    ManagerId = t.Stage.Project.ManagerUserId,
                    t.TargetType,
                    t.Status,
                    t.Progress,
                    t.PlannedEndDate,
                    DepartmentId = t.TargetType == StudyTaskTarget.Department ? t.DepartmentId
                        : t.TargetType == StudyTaskTarget.Office ? (int?)t.Office!.DepartmentId : t.Assignee!.DepartmentId,
                    Department = t.TargetType == StudyTaskTarget.Department ? t.Department!.Name
                        : t.TargetType == StudyTaskTarget.Office ? t.Office!.Department.Name
                        : t.Assignee!.Department != null ? t.Assignee.Department.Name : null,
                    Office = t.TargetType == StudyTaskTarget.Office ? t.Office!.Name
                        : t.TargetType == StudyTaskTarget.User && t.Assignee!.Office != null ? t.Assignee.Office.Name : null,
                    User = t.TargetType == StudyTaskTarget.User ? t.Assignee!.FullName : null
                }).ToListAsync(ct);
            tasks = tasks.Where(t => all || t.ManagerId == me || (myDepartment != null && t.DepartmentId == myDepartment)).ToList();

            var by = f.Int(By) ?? 1;
            if (by == 3) tasks = tasks.Where(t => t.User != null).ToList();
            var today = DateTime.Today;
            var rows = tasks
                .GroupBy(t => by switch
                {
                    2 => (Name: t.Office ?? "— على القسم مباشرة —", Department: t.Department ?? "—"),
                    3 => (Name: t.User!, Department: t.Department ?? "—"),
                    _ => (Name: t.Department ?? "— بلا قسم —", Department: "")
                })
                .OrderByDescending(g => g.Count())
                .Select(g => (by == 1 ? new object?[] { g.Key.Name } : [g.Key.Name, g.Key.Department]).Concat(new object?[]
                {
                    g.Count(), g.Count(t => t.Status == StudyTaskStatus.NotStarted),
                    g.Count(t => t.Status == StudyTaskStatus.InProgress), g.Count(t => t.Status == StudyTaskStatus.Done),
                    g.Count(t => t.Status != StudyTaskStatus.Done && t.PlannedEndDate != null && t.PlannedEndDate.Value.Date < today),
                    Math.Round(g.Average(t => t.Progress), 1), g.Select(t => t.ProjectId).Distinct().Count()
                }).ToArray()).ToList();

            List<ReportColumnDto> columns = [Col(by switch { 2 => "المكتب", 3 => "الموظف", _ => "القسم" })];
            if (by != 1) columns.Add(Col("القسم"));
            columns.AddRange(
            [
                Col("المهام", Ct.Number, sum: true), Col("لم تبدأ", Ct.Number, sum: true), Col("جارية", Ct.Number, sum: true),
                Col("منجزة", Ct.Number, sum: true), Col("متأخرة", Ct.Number, sum: true), Col("متوسط الإنجاز %", Ct.Decimal), Col("المشاريع", Ct.Number)
            ]);
            return Slice(columns, rows, run);
        }
    }
}
