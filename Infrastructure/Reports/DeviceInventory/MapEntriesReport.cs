using System.Globalization;
using System.Text.Json;
using Application.Common;
using Application.DTOs.Response.Reports;
using Application.Features.MapLayers;
using Application.Interfaces.Reports;
using Domain.Entities.MapLayers;
using Domain.Enums.MapLayers;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Ct = Application.DTOs.Response.Reports.ReportColumnType;
using static Application.Features.Reports.ReportFilters;

namespace Infrastructure.Reports.DeviceInventory
{
    /// <summary>
    /// سجلات طبقة يدوية: حقولها الظاهرة أعمدة (الملفات بأسمائها). الطبقات من فرعي (أو أي فرع لنظرة المؤسسة)،
    /// والسجلات بحد MapLayerRules.EntryScopeFor (قسمي، فرعي مع ViewBranchMapEntries، أو الكل).
    /// </summary>
    public class MapEntriesReport : ReportBase
    {
        private const string Layer = "layer", Site = "site";

        public MapEntriesReport(DataContext db) : base(db) { }

        public override string Key => "map-entries";
        public override string Title => "سجلات طبقة";
        public override string Group => "الأجهزة والخريطة";
        public override string Description => "سجلات طبقة يدوية على المواقع: حقولها أعمدة، مع الموقع والقسم ومن أضافها";
        public override string Permission => "ExportMapEntriesReport";
        public override bool Landscape => true;

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            var wide = viewer.IsOrganizationWide;
            var ownBranch = viewer.User.BranchId;
            if (!wide && ownBranch == null) return [];

            var layers = await Db.MapLayers.AsNoTracking()
                .Where(l => l.Source == "" && (wide || l.BranchId == ownBranch))
                .OrderBy(l => l.Branch.Name).ThenBy(l => l.SortOrder).ThenBy(l => l.Name)
                .Select(l => new { l.Id, l.Name, l.BranchId, Branch = l.Branch.Name, l.IsActive }).ToListAsync(ct);

            var filters = new List<ReportFilterDto>();
            if (wide)
                filters.Add(Select(Branch, "الفرع", layers.GroupBy(l => new { l.BranchId, l.Branch })
                    .Select(g => new ReportOptionDto(g.Key.BranchId.ToString(), g.Key.Branch))));
            filters.Add(Select(Layer, "الطبقة", layers.Select(l => new ReportOptionDto(l.Id.ToString(),
                    (wide ? $"{l.Name} — {l.Branch}" : l.Name) + (l.IsActive ? "" : " (معطّلة)"), wide ? l.BranchId.ToString() : null)),
                dependsOn: wide ? Branch : null, required: true));

            var scope = MapLayerRules.EntryScopeFor(viewer);
            if (scope.All || scope.BranchId != null)
            {
                var departments = await Db.Departments.AsNoTracking()
                    .Where(d => scope.All || d.BranchId == scope.BranchId).OrderBy(d => d.Name)
                    .Select(d => new ReportOptionDto(d.Id.ToString(), scope.All ? d.Name + " — " + d.Branch.Name : d.Name, scope.All ? d.BranchId.ToString() : null))
                    .ToListAsync(ct);
                filters.Add(Select(Department, "القسم", departments, dependsOn: wide ? Branch : null));
            }
            filters.Add(Text(Site, "الموقع", "جزء من اسم الموقع"));
            return filters;
        }

        public override async Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var f = run.Filters;
            var layerId = f.Int(Layer) ?? throw new InvalidOperationException("اختر «الطبقة»");
            var layer = await Db.MapLayers.AsNoTracking().Include(l => l.Fields).FirstOrDefaultAsync(l => l.Id == layerId, ct)
                ?? throw new KeyNotFoundException("الطبقة غير موجودة");
            if (!MapLayerRules.CanAccessLayer(run.Viewer, layer))
                throw new UnauthorizedAccessException("هذه الطبقة تتبع فرعاً آخر");
            var fields = layer.Fields.Where(x => !x.IsHidden).OrderBy(x => x.SortOrder).ThenBy(x => x.Id).ToList();

            var query = Db.MapEntries.AsNoTracking().Where(e => e.LayerId == layerId).Where(MapLayerRules.EntryScopeFor(run.Viewer).Predicate());
            if (f.Int(Department) is int department) query = query.Where(e => e.DepartmentId == department);
            if (Blank(f.Text(Site)) is string site) query = query.Where(e => e.Site.Name.Contains(site));

            var rows = query.OrderBy(e => e.Site.Name).ThenBy(e => e.Id).Select(e => new
            {
                Site = e.Site.Name,
                e.Site.GovernorateCode,
                Department = e.Department != null ? e.Department.Name : null,
                e.Values,
                Creator = e.CreatedByUser.FullName,
                e.CreatedAt,
                e.UpdatedAt,
                Files = e.Files.Select(x => new { x.FieldId, x.FileName }).ToList()
            });

            var columns = new List<ReportColumnDto> { Col("الموقع"), Col("المحافظة", print: false), Col("القسم") };
            columns.AddRange(fields.Select((field, i) => Col(field.Label, field.Type switch
            {
                MapFieldType.Number => Ct.Decimal,
                MapFieldType.Date => Ct.Date,
                _ => Ct.Text
            }, print: i < 6 && field.Type is not (MapFieldType.LongText or MapFieldType.Files))));
            columns.AddRange([Col("أضافه"), Col("تاريخ الإضافة", Ct.Date), Col("آخر تعديل", Ct.Date, print: false)]);

            return await QueryAsync(rows, run, columns, x =>
            {
                var values = MapLayerRules.ParseValues(x.Values);
                var row = new List<object?> { x.Site, Governorates.NameOf(x.GovernorateCode), x.Department ?? "مستوى الفرع" };
                foreach (var field in fields)
                    row.Add(field.Type == MapFieldType.Files
                        ? string.Join("، ", x.Files.Where(file => file.FieldId == field.Id).Select(file => file.FileName)) is { Length: > 0 } names ? names : null
                        : Value(field, values.TryGetValue(field.Id.ToString(CultureInfo.InvariantCulture), out var raw) ? raw : null));
                row.AddRange([x.Creator, x.CreatedAt.Date, x.UpdatedAt?.Date]);
                return [.. row];
            }, ct);
        }

        /// <summary>قيمة حقل بنوعها (رقم/تاريخ/نعم-لا/نص) — القيم المحفوظة نظيفة (MapLayerRules.NormalizeValues)</summary>
        private static object? Value(MapLayerField field, JsonElement? raw)
        {
            if (raw is not JsonElement value || value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined) return null;
            return field.Type switch
            {
                MapFieldType.Number when value.ValueKind == JsonValueKind.Number => value.GetDecimal(),
                MapFieldType.Date when value.ValueKind == JsonValueKind.String
                    && DateTime.TryParseExact(value.GetString(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) => date,
                MapFieldType.YesNo => value.ValueKind switch { JsonValueKind.True => "نعم", JsonValueKind.False => "لا", _ => null },
                _ => value.ValueKind == JsonValueKind.String ? value.GetString() : value.GetRawText()
            };
        }
    }
}
