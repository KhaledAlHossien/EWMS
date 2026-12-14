using Application.Common;
using Application.DTOs.Response.Reports;
using Application.Features.Maintenance;
using Application.Interfaces.Reports;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Ct = Application.DTOs.Response.Reports.ReportColumnType;
using static Application.Features.Reports.ReportFilters;

namespace Infrastructure.Reports.Maintenance
{
    /// <summary>طلبات الصيانة المسجّلة في فترة</summary>
    public class MaintenanceRequestsReport : MaintenanceReportBase
    {
        private const string Status = "status", Technician = "technician", DeviceType = "deviceType", Damage = "damage", Client = "client";

        public MaintenanceRequestsReport(DataContext db) : base(db) { }

        public override string Key => "maintenance-requests";
        public override string Title => "طلبات الصيانة";
        public override string Description => "طلبات الصيانة المسجّلة في فترة: العميل والجهاز والعطل والحالة والفني ومدة الإصلاح وكلفة القطع";
        public override string Permission => "ExportMaintenanceRequestsReport";
        public override bool Landscape => true;

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            var filters = await CommonFiltersAsync(viewer, ct);
            var statuses = await Db.MaintenanceRequestStatuses.AsNoTracking().OrderBy(s => s.Stage).ThenBy(s => s.Id)
                .Select(s => new ReportOptionDto(s.Id.ToString(), s.Name, null)).ToListAsync(ct);
            filters.Add(Select(Status, "الحالة", statuses));

            var boundary = BoundaryFor(viewer);
            if (boundary != null && (boundary.All || boundary.DepartmentId != null))
            {
                var technicians = await Db.MaintenanceRequests.AsNoTracking().Where(MaintenanceRules.RequestFilter(boundary))
                    .Select(r => new { r.UserId, r.User.FullName }).Distinct().OrderBy(t => t.FullName).ToListAsync(ct);
                filters.Add(Select(Technician, "الفني", technicians.Select(t => new ReportOptionDto(t.UserId.ToString(), t.FullName))));
            }

            var types = await Db.DeviceTypes.AsNoTracking().OrderBy(t => t.Name)
                .Select(t => new ReportOptionDto(t.Id.ToString(), t.Name, null)).ToListAsync(ct);
            filters.Add(Select(DeviceType, "نوع الجهاز", types));
            var damages = await Db.DamageTypes.AsNoTracking().OrderBy(t => t.Name)
                .Select(t => new ReportOptionDto(t.Id.ToString(), t.Name, null)).ToListAsync(ct);
            filters.Add(Select(Damage, "نوع العطل", damages));
            filters.Add(Text(Client, "العميل", "جزء من الاسم"));
            return filters;
        }

        public override Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var f = run.Filters;
            var query = Requests(run);
            if (f.Int(Status) is int status) query = query.Where(r => r.MaintenanceRequestStatusId == status);
            if (f.Int(Technician) is int technician) query = query.Where(r => r.UserId == technician);
            if (f.Int(DeviceType) is int type) query = query.Where(r => r.DeviceMaintenance.DeviceTypeId == type);
            if (f.Int(Damage) is int damage) query = query.Where(r => r.DamageTypeId == damage);
            if (Blank(f.Text(Client)) is string client) query = query.Where(r => r.ClientName.Contains(client));

            var rows = query.OrderByDescending(r => r.CreatedAt).Select(r => new
            {
                r.Id,
                r.CreatedAt,
                r.ClientName,
                Device = r.DeviceMaintenance.Name,
                r.DeviceMaintenance.SerialNumber,
                r.DeviceMaintenance.Model,
                Type = r.DeviceMaintenance.DeviceType.Name,
                Company = r.DeviceMaintenance.DeviceCompany.Name,
                Damage = r.DamageType.Name,
                Status = r.MaintenanceRequestStatus.Name,
                Technician = r.User.FullName,
                Department = r.Department != null ? r.Department.Name : null,
                r.StartedAt,
                r.CompletedAt,
                r.DeliveredAt,
                Parts = Db.MaintenanceRequestParts.Where(p => p.MaintenanceRequestId == r.Id).Sum(p => (decimal?)(p.Quantity * p.UnitCost)) ?? 0m
            });

            ReportColumnDto[] columns =
            [
                Col("رقم الطلب"), Col("تاريخ التسجيل", Ct.Date), Col("العميل"), Col("الجهاز"), Col("الرقم التسلسلي"),
                Col("الموديل", print: false), Col("النوع", print: false), Col("الشركة", print: false), Col("العطل"), Col("الحالة"), Col("الفني"),
                Col("القسم", print: false), Col("البدء", Ct.Date, print: false), Col("الإنجاز", Ct.Date, print: false),
                Col("أيام الإصلاح", Ct.Decimal), Col("كلفة القطع", Ct.Money, sum: true), Col("التسليم", Ct.Date, print: false)
            ];
            return QueryAsync(rows, run, columns, x => new object?[]
            {
                MaintenanceRules.RequestNumber(x.Id, x.CreatedAt), x.CreatedAt.Date, x.ClientName, x.Device, x.SerialNumber, x.Model,
                x.Type, x.Company, x.Damage, x.Status, x.Technician, x.Department, x.StartedAt?.Date, x.CompletedAt?.Date,
                RepairDays(x.StartedAt, x.CompletedAt), x.Parts, x.DeliveredAt?.Date
            }, ct);
        }
    }
}
