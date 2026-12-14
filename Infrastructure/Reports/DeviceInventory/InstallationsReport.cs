using Application.Common;
using Application.DTOs.Response.Reports;
using Application.Features.DeviceInventory;
using Application.Interfaces.Reports;
using Domain.Enums.DeviceInventory;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Ct = Application.DTOs.Response.Reports.ReportColumnType;
using static Application.Features.Reports.ReportFilters;

namespace Infrastructure.Reports.DeviceInventory
{
    /// <summary>تركيبات الأجهزة (بلا كلمات السر) — حدّ DeviceInventoryRules.ScopeFor (قسمي، فرعي مع ViewBranchDevices، أو الكل)</summary>
    public class InstallationsReport : ReportBase
    {
        private const string Site = "site", Category = "category", Status = "status", Unverified = "unverified";

        public InstallationsReport(DataContext db) : base(db) { }

        public override string Key => "installations";
        public override string Title => "التركيبات";
        public override string Group => "الأجهزة والخريطة";
        public override string Description => "تركيبات الأجهزة على المواقع (بلا كلمات السر)، ومنها المعطّلة وما لم يُتحقَّق منه منذ مدة";
        public override string Permission => "ExportInstallationsReport";
        public override bool Landscape => true;

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            var scope = DeviceInventoryRules.ScopeFor(viewer);
            var filters = new List<ReportFilterDto> { GovernorateOptions.Filter(), Text(Site, "الموقع", "جزء من اسم الموقع") };
            filters.AddRange(await UnitFiltersAsync(scope.All, scope.BranchId, ct));
            var categories = await Db.Devices.AsNoTracking().Where(d => d.Category != "").Select(d => d.Category).Distinct().OrderBy(c => c).ToListAsync(ct);
            filters.Add(Select(Category, "فئة الجهاز", categories.Select(c => new ReportOptionDto(c, c))));
            filters.Add(Select(Status, "الحالة", Enum.GetValues<InstallationStatus>()
                .Select(s => new ReportOptionDto(((int)s).ToString(), DeviceInventoryRules.StatusAr(s)))));
            filters.Add(Number(Unverified, "لم يُتحقَّق منها منذ (يوم)", "تشمل ما لم يُتحقَّق منه أبداً"));
            return filters;
        }

        public override Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var f = run.Filters;
            var query = Db.DeviceSites.AsNoTracking().Where(DeviceInventoryRules.ScopeFor(run.Viewer).Predicate());
            if (Blank(f.Text(GovernorateOptions.Key)) is string governorate) query = query.Where(i => i.Site.GovernorateCode == governorate);
            if (Blank(f.Text(Site)) is string site) query = query.Where(i => i.Site.Name.Contains(site));
            if (f.Int(Branch) is int branch) query = query.Where(i => i.BranchId == branch);
            if (f.Int(Department) is int department) query = query.Where(i => i.DepartmentId == department);
            if (Blank(f.Text(Category)) is string category) query = query.Where(i => i.Device.Category == category);
            if (f.Int(Status) is int status) query = query.Where(i => (int)i.Status == status);
            if (f.Int(Unverified) is int days)
            {
                var since = DateTime.Today.AddDays(-days);
                query = query.Where(i => i.LastVerifiedAt == null || i.LastVerifiedAt < since);
            }

            var rows = query.OrderBy(i => i.Site.Name).ThenBy(i => i.Device.Name).Select(i => new
            {
                Site = i.Site.Name,
                i.Site.GovernorateCode,
                Device = i.Device.Name,
                i.Device.Model,
                i.Device.Category,
                i.SN,
                i.InstallLocation,
                i.Ip,
                i.SubnetMask,
                i.UserName,
                i.InstallDate,
                i.LastVerifiedAt,
                i.Status,
                Department = i.Department != null ? i.Department.Name : null,
                i.Note
            });

            ReportColumnDto[] columns =
            [
                Col("الموقع"), Col("المحافظة"), Col("الجهاز"), Col("الموديل", print: false), Col("الفئة"), Col("الرقم التسلسلي", print: false),
                Col("مكان التركيب", print: false), Col("IP"), Col("قناع الشبكة", print: false), Col("المستخدم", print: false),
                Col("تاريخ التركيب", Ct.Date, print: false), Col("آخر تحقق", Ct.Date), Col("الحالة"), Col("القسم"), Col("ملاحظات", print: false)
            ];
            return QueryAsync(rows, run, columns, x => new object?[]
            {
                x.Site, Governorates.NameOf(x.GovernorateCode), x.Device, Blank(x.Model), Blank(x.Category), Blank(x.SN), Blank(x.InstallLocation),
                x.Ip, x.SubnetMask, x.UserName, x.InstallDate?.Date, x.LastVerifiedAt?.Date, DeviceInventoryRules.StatusAr(x.Status),
                x.Department ?? "بلا قسم", Blank(x.Note)
            }, ct);
        }
    }
}
