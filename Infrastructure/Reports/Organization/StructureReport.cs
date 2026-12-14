using Application.Common;
using Application.DTOs.Response.Reports;
using Application.Interfaces.Reports;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Ct = Application.DTOs.Response.Reports.ReportColumnType;
using static Application.Features.Reports.ReportFilters;

namespace Infrastructure.Reports.Organization
{
    /// <summary>
    /// الهيكل التنظيمي: صف لكل فرع وقسم ومكتب مع عدد موظفيه النشطين والموقوفين — حدّ StructureScope.
    /// موظفو الفرع بلا قسم (والقسم بلا مكتب) في صف «مباشرة» كي يساوي مجموع الصفوف عدد الموظفين.
    /// </summary>
    public class StructureReport : ReportBase
    {
        public StructureReport(DataContext db) : base(db) { }

        public override string Key => "structure";
        public override string Title => "الهيكل التنظيمي";
        public override string Group => "الموظفون والهيكل";
        public override string Description => "الفروع وأقسامها ومكاتبها مع عدد الموظفين النشطين والموقوفين في كل وحدة";
        public override string Permission => "ExportStructureReport";

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            if (StructureScope.BranchOf(viewer) != null) return [];
            var branches = await Db.Branches.AsNoTracking().OrderBy(b => b.Name)
                .Select(b => new ReportOptionDto(b.Id.ToString(), b.Name, null)).ToListAsync(ct);
            return [Select(Branch, "الفرع", branches)];
        }

        public override async Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var limit = StructureScope.BranchOf(run.Viewer) ?? run.Filters.Int(Branch);
            var branches = await Db.Branches.AsNoTracking().Where(b => limit == null || b.Id == limit)
                .OrderBy(b => b.Name).Select(b => new { b.Id, b.Name }).ToListAsync(ct);
            var departments = await Db.Departments.AsNoTracking().Where(d => limit == null || d.BranchId == limit)
                .OrderBy(d => d.Name).Select(d => new { d.Id, d.Name, d.BranchId }).ToListAsync(ct);
            var offices = await Db.Offices.AsNoTracking().Where(o => limit == null || o.Department.BranchId == limit)
                .OrderBy(o => o.Name).Select(o => new { o.Id, o.Name, o.DepartmentId }).ToListAsync(ct);
            var counts = await Db.Users.AsNoTracking().Where(u => u.BranchId != null && (limit == null || u.BranchId == limit))
                .GroupBy(u => new { u.BranchId, u.DepartmentId, u.OfficeId, u.IsActive })
                .Select(g => new { g.Key.BranchId, g.Key.DepartmentId, g.Key.OfficeId, g.Key.IsActive, Count = g.Count() })
                .ToListAsync(ct);

            object?[] Row(string branch, string department, string office, Func<int?, int?, int?, bool> match)
            {
                var active = counts.Where(c => c.IsActive && match(c.BranchId, c.DepartmentId, c.OfficeId)).Sum(c => c.Count);
                var inactive = counts.Where(c => !c.IsActive && match(c.BranchId, c.DepartmentId, c.OfficeId)).Sum(c => c.Count);
                return [branch, department, office, active, inactive, active + inactive];
            }

            var rows = new List<object?[]>();
            foreach (var b in branches)
            {
                var direct = Row(b.Name, "— مباشرة على الفرع —", "—", (br, d, _) => br == b.Id && d == null);
                if ((int)direct[5]! > 0) rows.Add(direct);
                foreach (var d in departments.Where(x => x.BranchId == b.Id))
                {
                    var inDepartment = Row(b.Name, d.Name, "— مباشرة على القسم —", (_, dep, o) => dep == d.Id && o == null);
                    var departmentOffices = offices.Where(o => o.DepartmentId == d.Id).ToList();
                    if ((int)inDepartment[5]! > 0 || departmentOffices.Count == 0) rows.Add(inDepartment);
                    foreach (var o in departmentOffices)
                        rows.Add(Row(b.Name, d.Name, o.Name, (_, _, office) => office == o.Id));
                }
            }

            ReportColumnDto[] columns =
            [
                Col("الفرع"), Col("القسم"), Col("المكتب"),
                Col("نشطون", Ct.Number, sum: true), Col("موقوفون", Ct.Number, sum: true), Col("المجموع", Ct.Number, sum: true)
            ];
            return Slice(columns, rows, run);
        }
    }
}
