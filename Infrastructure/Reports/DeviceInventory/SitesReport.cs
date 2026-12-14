using System.Globalization;
using Application.Common;
using Application.DTOs.Response.Reports;
using Application.Features.DeviceInventory;
using Application.Interfaces.Reports;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Ct = Application.DTOs.Response.Reports.ReportColumnType;
using static Application.Features.Reports.ReportFilters;

namespace Infrastructure.Reports.DeviceInventory
{
    /// <summary>سجل المواقع المشترك (كل المواقع)، وعدد التركيبات فيه ضمن حد تركيبات المستخدم</summary>
    public class SitesReport : ReportBase
    {
        private const string Name = "name", NoCoordinates = "noCoordinates";

        public SitesReport(DataContext db) : base(db) { }

        public override string Key => "sites";
        public override string Title => "المواقع";
        public override string Group => "الأجهزة والخريطة";
        public override string Description => "سجل المواقع المشترك: المحافظة والإحداثيات وجهة التواصل والجهة المسؤولة وعدد التركيبات التي تراها";
        public override string Permission => "ExportSitesReport";

        public override Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct) => Task.FromResult(new List<ReportFilterDto>
        {
            GovernorateOptions.Filter(),
            Text(Name, "الموقع", "جزء من الاسم"),
            Select(NoCoordinates, "الإحداثيات", YesOnly("بلا إحداثيات فقط"))
        });

        public override Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var f = run.Filters;
            var installations = Db.DeviceSites.Where(DeviceInventoryRules.ScopeFor(run.Viewer).Predicate());
            var query = Db.Sites.AsNoTracking();
            if (Blank(f.Text(GovernorateOptions.Key)) is string governorate) query = query.Where(s => s.GovernorateCode == governorate);
            if (Blank(f.Text(Name)) is string name) query = query.Where(s => s.Name.Contains(name));
            if (f.Text(NoCoordinates) == "1") query = query.Where(s => s.Latitude == null || s.Longitude == null);

            var rows = query.OrderBy(s => s.Name).Select(s => new
            {
                s.Name,
                s.GovernorateCode,
                s.Latitude,
                s.Longitude,
                s.ContactName,
                s.ContactPhone,
                s.ResponsibleParty,
                s.Description,
                Installations = installations.Count(i => i.SiteId == s.Id)
            });

            ReportColumnDto[] columns =
            [
                Col("الموقع"), Col("المحافظة"), Col("خط العرض", print: false), Col("خط الطول", print: false), Col("جهة التواصل"),
                Col("هاتفها"), Col("الجهة المسؤولة"), Col("التركيبات", Ct.Number, sum: true), Col("الوصف", print: false)
            ];
            return QueryAsync(rows, run, columns, x => new object?[]
            {
                x.Name, Governorates.NameOf(x.GovernorateCode),
                x.Latitude?.ToString("0.######", CultureInfo.InvariantCulture), x.Longitude?.ToString("0.######", CultureInfo.InvariantCulture),
                Blank(x.ContactName), Blank(x.ContactPhone), Blank(x.ResponsibleParty), x.Installations, Blank(x.Description)
            }, ct);
        }
    }
}
