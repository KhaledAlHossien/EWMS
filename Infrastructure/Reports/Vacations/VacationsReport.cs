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
    /// <summary>سجل الإجازات الواقعة في فترة — حدّ VacationScope (كعرض الإجازات)</summary>
    public class VacationsReport : ReportBase
    {
        private const string Type = "type", Status = "status", Employee = "employee";

        public VacationsReport(DataContext db) : base(db) { }

        public override string Key => "vacations";
        public override string Title => "سجل الإجازات";
        public override string Group => "الإجازات";
        public override string Description => "الإجازات الواقعة في فترة: الموظف والنوع وأيام العمل والمدفوع منها والحالة ومن اعتمدها";
        public override string Permission => "ExportVacationsReport";
        public override bool Landscape => true;

        private static readonly VacationStatus[] Statuses =
            [VacationStatus.PendingManager, VacationStatus.PendingBranchManager, VacationStatus.Approved, VacationStatus.Rejected, VacationStatus.Cancelled];

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            var scope = VacationScope.For(viewer);
            var filters = Period(YearStart, YearEnd).ToList();
            filters.AddRange(await UnitFiltersAsync(scope.All, scope.BranchId, ct));
            var types = await Db.VacationType.AsNoTracking().OrderBy(t => t.Name)
                .Select(t => new ReportOptionDto(t.Id.ToString(), t.Name, null)).ToListAsync(ct);
            filters.Add(Select(Type, "نوع الإجازة", types));
            filters.Add(Select(Status, "الحالة", Statuses.Select(s => new ReportOptionDto(((int)s).ToString(), VacationRules.StatusAr(s)))));
            if (scope.SeesOthers) filters.Add(Text(Employee, "الموظف", "الاسم أو الرقم الذاتي"));
            return filters;
        }

        public override Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var f = run.Filters;
            var query = Db.Vacation.AsNoTracking().Where(VacationScope.For(run.Viewer).Predicate());
            if (f.Date(From) is DateTime from) query = query.Where(v => v.EndVac >= from);
            if (f.Date(To) is DateTime to) query = query.Where(v => v.StartVac <= to);
            if (f.Int(Branch) is int branch) query = query.Where(v => v.BranchId == branch);
            if (f.Int(Department) is int department) query = query.Where(v => v.DepartmentId == department);
            if (f.Int(Type) is int type) query = query.Where(v => v.VacationTypeId == type);
            if (f.Int(Status) is int status) query = query.Where(v => (int)v.Status == status);
            if (Blank(f.Text(Employee)) is string employee)
            {
                var id = employee.ToUpperInvariant();
                query = query.Where(v => v.User.FullName.Contains(employee) || v.User.PersonalIdNumber == id);
            }

            var rows = query
                .OrderBy(v => v.StartVac).ThenBy(v => v.User.FullName)
                .Select(v => new
                {
                    v.Id,
                    v.CreatedAt,
                    Employee = v.User.FullName,
                    v.User.PersonalIdNumber,
                    Branch = v.Branch.Name,
                    Department = v.Department.Name,
                    Type = v.VacationType.Name,
                    v.StartVac,
                    v.EndVac,
                    v.VacDayCount,
                    v.Status,
                    v.PaidDays,
                    v.UnpaidDays,
                    First = v.FirstApprovedByUser != null ? v.FirstApprovedByUser.FullName : null,
                    Final = v.FinalApprovedByUser != null ? v.FinalApprovedByUser.FullName : null,
                    v.FinalApprovedAt,
                    Rejected = v.RejectedByUser != null ? v.RejectedByUser.FullName : null,
                    v.RejectedAtStage,
                    v.RejectionReason
                });

            ReportColumnDto[] columns =
            [
                Col("رقم الطلب"), Col("الموظف"), Col("الرقم الذاتي", print: false), Col("الفرع", print: false), Col("القسم"), Col("النوع"),
                Col("من", Ct.Date), Col("إلى", Ct.Date), Col("أيام العمل", Ct.Number, sum: true), Col("مدفوع", Ct.Number, sum: true), Col("غير مدفوع", Ct.Number, sum: true),
                Col("الحالة"), Col("تاريخ التقديم", Ct.Date, print: false), Col("الموافقة الأولى", print: false), Col("الاعتماد النهائي"),
                Col("تاريخ الاعتماد", Ct.Date, print: false), Col("الرفض", print: false)
            ];

            return QueryAsync(rows, run, columns, x =>
            {
                var approved = x.Status == VacationStatus.Approved;
                var rejection = x.Status == VacationStatus.Rejected
                    ? $"{(x.RejectedAtStage == VacationStatus.PendingBranchManager ? "المرحلة النهائية" : "المرحلة الأولى")} — {x.Rejected} — {x.RejectionReason}"
                    : null;
                return
                [
                    VacationRules.RequestNumber(x.Id, x.CreatedAt), x.Employee, x.PersonalIdNumber, x.Branch, x.Department, x.Type,
                    x.StartVac.Date, x.EndVac.Date, x.VacDayCount, approved ? x.PaidDays : null, approved ? x.UnpaidDays : null,
                    VacationRules.StatusAr(x.Status), x.CreatedAt.Date, x.First, x.Final, x.FinalApprovedAt?.Date, rejection
                ];
            }, ct);
        }
    }
}
