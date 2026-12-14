using Application.Common;
using Application.DTOs.Response.Reports;
using Application.Features.Maintenance;
using Application.Interfaces.Reports;
using Domain.Entities.Maintenance;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using static Application.Features.Reports.ReportFilters;

namespace Infrastructure.Reports.Maintenance
{
    /// <summary>
    /// أساس تقارير طلبات الصيانة: حدّ MaintenanceRules (طلباتي، وطلبات قسمي مع ViewDepartmentMaintenance، والكل لمدير النظام)
    /// محسوب بصلاحية التقرير نفسها، وفلاتر الفترة والفرع/القسم (لمدير النظام فقط، فغيره لا يرى إلا قسمه).
    /// </summary>
    public abstract class MaintenanceReportBase : ReportBase
    {
        protected MaintenanceReportBase(DataContext db) : base(db) { }

        public override string Group => "الصيانة وقطع الغيار";

        protected MaintenanceRules.Boundary? BoundaryFor(Viewer viewer) => MaintenanceRules.ViewBoundary(viewer, Permission);

        protected async Task<List<ReportFilterDto>> CommonFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            var filters = Period(YearStart, DateTime.Today).ToList();
            filters.AddRange(await UnitFiltersAsync(BoundaryFor(viewer)?.All == true, null, ct));
            return filters;
        }

        protected IQueryable<MaintenanceRequest> Requests(ReportRun run)
        {
            var f = run.Filters;
            var query = Db.MaintenanceRequests.AsNoTracking().Where(MaintenanceRules.RequestFilter(BoundaryFor(run.Viewer)));
            if (f.Date(From) is DateTime from) query = query.Where(r => r.CreatedAt >= from);
            if (f.EndOfDay(To) is DateTime to) query = query.Where(r => r.CreatedAt <= to);
            if (f.Int(Branch) is int branch) query = query.Where(r => r.Department != null && r.Department.BranchId == branch);
            if (f.Int(Department) is int department) query = query.Where(r => r.DepartmentId == department);
            return query;
        }

        protected static decimal? RepairDays(DateTime? started, DateTime? completed) =>
            started is DateTime s && completed is DateTime c && c >= s ? Math.Round((decimal)(c - s).TotalDays, 1) : null;
    }
}
