using Application.Common;
using Application.DTOs.Response.Reports;
using Application.Interfaces.Reports;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Ct = Application.DTOs.Response.Reports.ReportColumnType;
using static Application.Features.Reports.ReportFilters;

namespace Infrastructure.Reports.Organization
{
    /// <summary>الموظفون — حدّ StructureScope (فرعي، والمؤسسة كلها لنظرة المؤسسة)</summary>
    public class UsersReport : ReportBase
    {
        private const string Office = "office", Role = "role", Status = "status", Name = "name";

        public UsersReport(DataContext db) : base(db) { }

        public override string Key => "users";
        public override string Title => "الموظفون";
        public override string Group => "الموظفون والهيكل";
        public override string Description => "الموظفون حسب الفرع والقسم والمكتب: الدور والهاتف والرقم الذاتي والحالة";
        public override string Permission => "ExportUsersReport";
        public override bool Landscape => true;

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            var limit = StructureScope.BranchOf(viewer);
            if (limit == 0) return [];

            var filters = await UnitFiltersAsync(limit == null, limit, ct);
            var offices = await Db.Offices.AsNoTracking()
                .Where(o => limit == null || o.Department.BranchId == limit)
                .OrderBy(o => o.Name)
                .Select(o => new ReportOptionDto(o.Id.ToString(), o.Name + " — " + o.Department.Name, o.DepartmentId.ToString()))
                .ToListAsync(ct);
            filters.Add(Select(Office, "المكتب", offices, dependsOn: Department));
            // الأدوار التي يحملها موظفو حدّي فقط (لا أدوار الفروع الأخرى)، وكلها لنظرة المؤسسة
            var roles = limit == null
                ? await Db.Roles.AsNoTracking().OrderBy(r => r.Name).Select(r => new ReportOptionDto(r.Id.ToString(), r.Name, null)).ToListAsync(ct)
                : (await Db.Users.AsNoTracking().Where(u => u.BranchId == limit).Select(u => new { u.RoleId, u.Role.Name }).Distinct().ToListAsync(ct))
                    .OrderBy(r => r.Name).Select(r => new ReportOptionDto(r.RoleId.ToString(), r.Name)).ToList();
            filters.Add(Select(Role, "الدور", roles));
            filters.Add(Select(Status, "الحالة", [new("1", "نشط"), new("0", "موقوف")]));
            filters.Add(Text(Name, "الموظف", "الاسم أو الرقم الذاتي"));
            return filters;
        }

        public override Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var f = run.Filters;
            var limit = StructureScope.BranchOf(run.Viewer);
            var query = Db.Users.AsNoTracking().Where(u => limit == null || u.BranchId == limit);
            if (f.Int(Branch) is int branch) query = query.Where(u => u.BranchId == branch);
            if (f.Int(Department) is int department) query = query.Where(u => u.DepartmentId == department);
            if (f.Int(Office) is int office) query = query.Where(u => u.OfficeId == office);
            if (f.Int(Role) is int role) query = query.Where(u => u.RoleId == role);
            if (f.Int(Status) is int status) query = query.Where(u => u.IsActive == (status == 1));
            if (Blank(f.Text(Name)) is string name)
            {
                var id = name.ToUpperInvariant();
                query = query.Where(u => u.FullName.Contains(name) || u.PersonalIdNumber == id);
            }

            var rows = query
                .OrderBy(u => u.Branch!.Name).ThenBy(u => u.Department!.Name).ThenBy(u => u.FullName)
                .Select(u => new
                {
                    u.FullName,
                    u.Email,
                    u.PersonalIdNumber,
                    u.PhoneNumber,
                    Role = u.Role.Name,
                    Branch = u.Branch != null ? u.Branch.Name : null,
                    Department = u.Department != null ? u.Department.Name : null,
                    Office = u.Office != null ? u.Office.Name : null,
                    u.IsActive,
                    u.CreatedAt
                });

            ReportColumnDto[] columns =
            [
                Col("الاسم"), Col("البريد", print: false), Col("الرقم الذاتي"), Col("الهاتف"), Col("الدور"),
                Col("الفرع"), Col("القسم"), Col("المكتب"), Col("الحالة"), Col("تاريخ الإضافة", Ct.Date, print: false)
            ];
            return QueryAsync(rows, run, columns, x => new object?[]
            {
                x.FullName, x.Email, x.PersonalIdNumber, x.PhoneNumber, x.Role, x.Branch, x.Department, x.Office,
                x.IsActive ? "نشط" : "موقوف", x.CreatedAt.Date
            }, ct);
        }
    }
}
