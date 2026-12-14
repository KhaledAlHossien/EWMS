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
    /// <summary>التكليفات ومواعيد الرد عليها: الموعد النهائي، وتاريخ إشعار الرد، والتأخر عنه بالأيام (المتأخر بلا رد يُحسب إلى اليوم)</summary>
    public class StudyAssignmentDeadlinesReport : ReportBase
    {
        private const string Priority = "priority", Late = "late";

        public StudyAssignmentDeadlinesReport(DataContext db) : base(db) { }

        public override string Key => "study-assignment-deadlines";
        public override string Title => "التكليفات ومواعيد الرد";
        public override string Group => "فرع الدراسات";
        public override string Description => "التكليفات (IPA) بموعد الرد النهائي لكل منها، وتاريخ إشعار الرد، والتأخر عن الموعد بالأيام حسب القسم المتابع";
        public override string Permission => "ExportStudyAssignmentDeadlinesReport";
        public override bool Landscape => true;

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            if (Limit(viewer) == 0) return [];
            var filters = Period(YearStart, YearEnd).ToList();
            filters.AddRange(await BranchFiltersAsync(Db, viewer, ct));
            filters.Add(await StudyDocumentFilters.DepartmentAsync(Db, viewer, "القسم المتابع", ct));
            filters.Add(Select(Priority, "الأولوية", Enum.GetValues<StudyPriority>().Select(p => new ReportOptionDto(((int)p).ToString(), StudyRules.Name(p)))));
            filters.Add(StudyDocumentFilters.DocumentStatus("حالة التكليف"));
            filters.Add(Select(Late, "المتأخرة فقط", YesOnly("تجاوزت موعد الرد")));
            return filters;
        }

        public override async Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var f = run.Filters;
            var requestIds = Apply(Requests(Db, run.Viewer), f).Select(r => r.Id);
            var query = Db.StudyAssignments.AsNoTracking().Where(a => requestIds.Contains(a.RequestId));
            if (f.Date(From) is DateTime from) query = query.Where(a => a.ReferralDate >= from);
            if (f.EndOfDay(To) is DateTime to) query = query.Where(a => a.ReferralDate <= to);
            if (f.Int(StudyDocumentFilters.Department) is int department) query = query.Where(a => a.FollowingDepartmentId == department);
            if (f.Int(Priority) is int priority) query = query.Where(a => (int)a.Priority == priority);
            query = f.Int(StudyDocumentFilters.Status) is int status
                ? query.Where(a => (int)a.Status == status)
                : query.Where(a => a.Status != StudyDocumentStatus.Cancelled);

            var items = await query
                .OrderBy(a => a.ResponseDeadline)
                .Select(a => new
                {
                    a.AssignmentNumber,
                    a.ReferralDate,
                    a.ResponseDeadline,
                    a.Priority,
                    Department = a.FollowingDepartment.Name,
                    a.ProjectCode,
                    a.Request.MainBeneficiary,
                    a.Status,
                    ResponseNumber = a.Response != null ? a.Response.ResponseNumber : null,
                    ResponseDate = a.Response != null && a.Response.Status != StudyDocumentStatus.Cancelled ? (DateTime?)a.Response.ResponseDate : null,
                    ResponseStatus = a.Response != null ? (StudyDocumentStatus?)a.Response.Status : null
                }).ToListAsync(ct);

            var today = DateTime.Today;
            var lateOnly = f.Int(Late) == 1;
            var rows = new List<object?[]>();
            foreach (var a in items)
            {
                // بلا رد: التأخر إلى اليوم ما دام التكليف معتمداً (المسودة والمعلّق لم يصلا إلى القسم المتابع بعد)
                var answered = a.ResponseDate?.Date;
                var reference = answered ?? (a.Status == StudyDocumentStatus.Approved ? today : (DateTime?)null);
                int? delay = reference is DateTime d ? (d - a.ResponseDeadline.Date).Days : null;
                if (lateOnly && delay is not > 0) continue;
                rows.Add([
                    a.AssignmentNumber, a.ReferralDate.Date, a.ResponseDeadline.Date, StudyRules.Name(a.Priority), a.Department, a.ProjectCode,
                    a.MainBeneficiary, StudyRules.Name(a.Status), a.ResponseNumber, answered,
                    a.ResponseStatus is StudyDocumentStatus s ? StudyRules.Name(s) : "لم يُكتب",
                    answered is DateTime r ? (r - a.ReferralDate.Date).Days : null, delay is int late ? Math.Max(0, late) : null
                ]);
            }

            ReportColumnDto[] columns =
            [
                Col("رقم التكليف"), Col("تاريخ الإحالة", Ct.Date), Col("موعد الرد", Ct.Date), Col("الأولوية"), Col("القسم المتابع"),
                Col("كود المشروع", print: false), Col("الجهة المستفيدة", print: false), Col("حالة التكليف", print: false),
                Col("رقم الرد"), Col("تاريخ الرد", Ct.Date), Col("حالة الرد"), Col("مدة الرد (يوم)", Ct.Number), Col("التأخر (يوم)", Ct.Number)
            ];
            return Slice(columns, rows, run);
        }
    }
}
