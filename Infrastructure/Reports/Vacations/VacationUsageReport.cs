using Application.Common;
using Application.DTOs.Response.Reports;
using Application.Features.Vacations;
using Application.Interfaces.Reports;
using Domain.Enums.Vacations;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Ct = Application.DTOs.Response.Reports.ReportColumnType;
using static Application.Features.Reports.ReportFilters;

namespace Infrastructure.Reports.Vacations
{
    /// <summary>استهلاك كل موظف في كل شهر من الإجازات المعتمدة (أجزاء الأشهر VacationSegment) — حدّ VacationScope</summary>
    public class VacationUsageReport : ReportBase
    {
        private const string Year = "year", Month = "month", Type = "type", Employee = "employee";

        public VacationUsageReport(DataContext db) : base(db) { }

        public override string Key => "vacation-usage";
        public override string Title => "استهلاك الإجازات الشهري";
        public override string Group => "الإجازات";
        public override string Description => "لكل موظف وشهر: أيام العمل المدفوعة وغير المدفوعة وعدد الإجازات، من الإجازات المعتمدة";
        public override string Permission => "ExportVacationUsageReport";

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            var scope = VacationScope.For(viewer);
            var thisYear = DateTime.Today.Year;
            var first = await Db.VacationSegments.MinAsync(s => (int?)s.StartDate.Year, ct) ?? thisYear;
            var years = Enumerable.Range(Math.Min(first, thisYear), thisYear + 1 - Math.Min(first, thisYear) + 1).Reverse()
                .Select(y => new ReportOptionDto(y.ToString(), y.ToString()));

            var filters = new List<ReportFilterDto>
            {
                Select(Year, "السنة", years, required: true, @default: thisYear.ToString()),
                Select(Month, "الشهر", Months.Names.Select((name, i) => new ReportOptionDto((i + 1).ToString(), name)))
            };
            filters.AddRange(await UnitFiltersAsync(scope.All, scope.BranchId, ct));
            var types = await Db.VacationType.AsNoTracking().OrderBy(t => t.Name)
                .Select(t => new ReportOptionDto(t.Id.ToString(), t.Name, null)).ToListAsync(ct);
            filters.Add(Select(Type, "نوع الإجازة", types));
            if (scope.SeesOthers) filters.Add(Text(Employee, "الموظف", "الاسم أو الرقم الذاتي"));
            return filters;
        }

        public override async Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var f = run.Filters;
            var year = f.Int(Year) ?? DateTime.Today.Year;
            var vacations = Db.Vacation.AsNoTracking().Where(VacationScope.For(run.Viewer).Predicate())
                .Where(v => v.Status == VacationStatus.Approved);
            if (f.Int(Branch) is int branch) vacations = vacations.Where(v => v.BranchId == branch);
            if (f.Int(Department) is int department) vacations = vacations.Where(v => v.DepartmentId == department);
            if (f.Int(Type) is int type) vacations = vacations.Where(v => v.VacationTypeId == type);
            if (Blank(f.Text(Employee)) is string employee)
            {
                var id = employee.ToUpperInvariant();
                vacations = vacations.Where(v => v.User.FullName.Contains(employee) || v.User.PersonalIdNumber == id);
            }

            var segments = vacations.SelectMany(v => v.Segments, (v, s) => new
            {
                VacationId = v.Id,
                v.UserId,
                Employee = v.User.FullName,
                v.User.PersonalIdNumber,
                Department = v.Department.Name,
                s.StartDate,
                s.IsPaid,
                s.Days
            }).Where(x => x.StartDate.Year == year);
            if (f.Int(Month) is int month) segments = segments.Where(x => x.StartDate.Month == month);

            var rows = (await segments.ToListAsync(ct))
                .GroupBy(x => new { x.UserId, x.Employee, x.PersonalIdNumber, x.Department, x.StartDate.Month })
                .OrderBy(g => g.Key.Employee).ThenBy(g => g.Key.Month)
                .Select(g =>
                {
                    var paid = g.Where(x => x.IsPaid).Sum(x => x.Days);
                    var unpaid = g.Where(x => !x.IsPaid).Sum(x => x.Days);
                    return new object?[]
                    {
                        g.Key.Employee, g.Key.PersonalIdNumber, g.Key.Department, Months.Of(year, g.Key.Month),
                        paid, unpaid, paid + unpaid, g.Select(x => x.VacationId).Distinct().Count()
                    };
                }).ToList();

            ReportColumnDto[] columns =
            [
                Col("الموظف"), Col("الرقم الذاتي", print: false), Col("القسم"), Col("الشهر"),
                Col("أيام مدفوعة", Ct.Number, sum: true), Col("أيام غير مدفوعة", Ct.Number, sum: true), Col("المجموع", Ct.Number, sum: true),
                Col("إجازات في الشهر", Ct.Number)
            ];
            return Slice(columns, rows, run);
        }
    }
}
