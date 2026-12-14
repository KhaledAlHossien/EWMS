using Application.Common;
using Application.DTOs.Response.Reports;
using Domain.Entities.Maintenance;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using static Application.Features.Reports.ReportFilters;

namespace Infrastructure.Reports.Maintenance
{
    /// <summary>
    /// أساس تقارير قطع الغيار: حدّ المخزون كما في SparePartRules — قطع قسمي، ومدير النظام كل الأقسام (مع فلتر القسم).
    /// حساب بلا قسم (غير مدير النظام) لا يرى شيئاً.
    /// </summary>
    public abstract class SparePartReportBase : ReportBase
    {
        protected const string Part = "part";

        protected SparePartReportBase(DataContext db) : base(db) { }

        public override string Group => "الصيانة وقطع الغيار";

        /// <summary>(الكل، قسمي) — قسم null وليس الكل = لا شيء</summary>
        protected static (bool All, int? Department) Stock(Viewer viewer) => (viewer.IsSuperAdmin, viewer.User.DepartmentId);

        protected IQueryable<SparePart> Parts(Viewer viewer)
        {
            var (all, own) = Stock(viewer);
            return Db.SpareParts.AsNoTracking().Where(p => all || (own != null && p.DepartmentId == own));
        }

        protected async Task<List<ReportFilterDto>> DepartmentFilterAsync(Viewer viewer, CancellationToken ct)
        {
            if (!Stock(viewer).All) return [];
            var departments = await Db.SpareParts.AsNoTracking().Select(p => new { p.DepartmentId, p.Department.Name, Branch = p.Department.Branch.Name })
                .Distinct().OrderBy(d => d.Name).ToListAsync(ct);
            return [Select(Department, "القسم", departments.Select(d => new ReportOptionDto(d.DepartmentId.ToString(), $"{d.Name} — {d.Branch}")))];
        }
    }
}
