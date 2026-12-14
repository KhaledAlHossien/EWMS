using Application.Common;
using Application.DTOs.Response.Reports;
using Application.Features.Maintenance;
using Application.Features.Maintenance.SpareParts;
using Application.Interfaces.Reports;
using Domain.Enums.Maintenance;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Ct = Application.DTOs.Response.Reports.ReportColumnType;
using static Application.Features.Reports.ReportFilters;

namespace Infrastructure.Reports.Maintenance
{
    /// <summary>حركات المخزون في فترة (إدخال/صرف/إرجاع/تسوية)</summary>
    public class SparePartMovementsReport : SparePartReportBase
    {
        private const string Type = "type";

        public SparePartMovementsReport(DataContext db) : base(db) { }

        public override string Key => "spare-part-movements";
        public override string Title => "حركات قطع الغيار";
        public override string Description => "إدخال وصرف وإرجاع وتسوية قطع الغيار في فترة: الكمية والكلفة والرصيد بعد الحركة والطلب";
        public override string Permission => "ExportSparePartMovementsReport";
        public override bool Landscape => true;

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            var filters = Period(MonthStart, DateTime.Today).ToList();
            filters.AddRange(await DepartmentFilterAsync(viewer, ct));
            var all = Stock(viewer).All;
            var parts = await Parts(viewer).OrderBy(p => p.Name)
                .Select(p => new ReportOptionDto(p.Id.ToString(), all ? p.Name + " — " + p.Department.Name : p.Name, all ? p.DepartmentId.ToString() : null))
                .ToListAsync(ct);
            filters.Add(Select(Part, "القطعة", parts, dependsOn: all ? Department : null));
            filters.Add(Select(Type, "الحركة", Enum.GetValues<SparePartMovementType>()
                .Select(t => new ReportOptionDto(((int)t).ToString(), SparePartRules.MovementAr(t)))));
            return filters;
        }

        public override Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var f = run.Filters;
            var (all, own) = Stock(run.Viewer);
            var query = Db.SparePartMovements.AsNoTracking().Where(m => all || (own != null && m.SparePart.DepartmentId == own));
            if (f.Date(From) is DateTime from) query = query.Where(m => m.Date >= from);
            if (f.EndOfDay(To) is DateTime to) query = query.Where(m => m.Date <= to);
            if (f.Int(Department) is int department) query = query.Where(m => m.SparePart.DepartmentId == department);
            if (f.Int(Part) is int part) query = query.Where(m => m.SparePartId == part);
            if (f.Int(Type) is int type) query = query.Where(m => (int)m.Type == type);

            var rows = query.OrderByDescending(m => m.Date).ThenByDescending(m => m.Id).Select(m => new
            {
                m.Date,
                Part = m.SparePart.Name,
                m.SparePart.PartNumber,
                Department = m.SparePart.Department.Name,
                m.Type,
                m.Quantity,
                m.UnitCost,
                m.BalanceAfter,
                m.MaintenanceRequestId,
                RequestCreated = m.MaintenanceRequest != null ? m.MaintenanceRequest.CreatedAt : (DateTime?)null,
                User = m.User.FullName,
                m.Note
            });

            ReportColumnDto[] columns =
            [
                Col("التاريخ", Ct.Date), Col("القطعة"), Col("رقم القطعة", print: false), Col("القسم", print: false), Col("الحركة"),
                Col("الكمية", Ct.Decimal), Col("كلفة الوحدة", Ct.Money), Col("القيمة", Ct.Money), Col("الرصيد بعد", Ct.Decimal),
                Col("الطلب"), Col("المستخدم"), Col("ملاحظة", print: false)
            ];
            return QueryAsync(rows, run, columns, x => new object?[]
            {
                x.Date.Date, x.Part, Blank(x.PartNumber), x.Department, SparePartRules.MovementAr(x.Type),
                x.Quantity, x.UnitCost, Math.Abs(x.Quantity) * x.UnitCost, x.BalanceAfter,
                x.MaintenanceRequestId is int id && x.RequestCreated is DateTime created ? MaintenanceRules.RequestNumber(id, created) : null,
                x.User, Blank(x.Note)
            }, ct);
        }
    }
}
