using Application.Common;
using Application.DTOs.Response.Reports;
using Application.Features.CentralStudies;
using Application.Interfaces.Reports;
using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using static Application.Features.Reports.ReportFilters;
using static Infrastructure.Reports.CentralStudies.StudyReportData;

namespace Infrastructure.Reports.CentralStudies
{
    /// <summary>
    /// فلاتر ما قبل المشروع المشتركة: قسم الحد (القسم المتابع) والحالة. الحد كله = حد صفحات الدراسات (فرعه، والمؤسسة لنظرة المؤسسة).
    /// </summary>
    internal static class StudyDocumentFilters
    {
        public const string Department = "department", Status = "status";

        public static async Task<ReportFilterDto> DepartmentAsync(DataContext db, Viewer viewer, string label, CancellationToken ct)
        {
            var limit = Limit(viewer);
            var departments = await db.Departments.AsNoTracking().Where(d => limit == null || d.BranchId == limit).OrderBy(d => d.Name)
                .Select(d => new ReportOptionDto(d.Id.ToString(), limit == null ? d.Name + " — " + d.Branch.Name : d.Name, limit == null ? d.BranchId.ToString() : null))
                .ToListAsync(ct);
            return Select(Department, label, departments, dependsOn: limit == null ? "branch" : null);
        }

        public static ReportFilterDto DocumentStatus(string label = "حالة الرد", string hint = "كل الحالات عدا الملغاة إن تُرك فارغاً") =>
            Select(Status, label, Enum.GetValues<StudyDocumentStatus>().Select(s => new ReportOptionDto(((int)s).ToString(), StudyRules.Name(s))), hint: hint);

        /// <summary>الردود ضمن الحد والفلاتر المشتركة (الفرع، فرع الدراسة، المحافظة، نوع العمل، الفترة على تاريخ الرد، الحالة)</summary>
        public static IQueryable<StudyAssignmentResponse> Responses(DataContext db, ReportRun run)
        {
            var f = run.Filters;
            var requestIds = Apply(Requests(db, run.Viewer), f).Select(r => r.Id);
            var query = db.StudyAssignmentResponses.AsNoTracking().Where(r => requestIds.Contains(r.Assignment.RequestId));
            if (f.Date(From) is DateTime from) query = query.Where(r => r.ResponseDate >= from);
            if (f.EndOfDay(To) is DateTime to) query = query.Where(r => r.ResponseDate <= to);
            if (f.Int(Department) is int department) query = query.Where(r => r.Assignment.FollowingDepartmentId == department);
            return f.Int(Status) is int status
                ? query.Where(r => (int)r.Status == status)
                : query.Where(r => r.Status != StudyDocumentStatus.Cancelled);
        }

        public static async Task<List<ReportFilterDto>> ResponseFiltersAsync(DataContext db, Viewer viewer, CancellationToken ct)
        {
            var filters = Period(YearStart, YearEnd).ToList();
            filters.AddRange(await BranchFiltersAsync(db, viewer, ct));
            filters.Add(GovernorateFilter());
            filters.Add(WorkTypeFilter());
            filters.Add(await DepartmentAsync(db, viewer, "القسم المتابع", ct));
            filters.Add(DocumentStatus());
            return filters;
        }
    }
}
