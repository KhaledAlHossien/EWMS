using Application.Common;
using Application.DTOs.Response.Reports;
using Application.Interfaces.Reports;
using Infrastructure.Persistence.Data;
using Ct = Application.DTOs.Response.Reports.ReportColumnType;
using static Application.Features.Reports.ReportFilters;

namespace Infrastructure.Reports.Maintenance
{
    /// <summary>رصيد كل قطعة الآن وقيمته</summary>
    public class SparePartStockReport : SparePartReportBase
    {
        private const string Below = "below", Name = "name";

        public SparePartStockReport(DataContext db) : base(db) { }

        public override string Key => "spare-part-stock";
        public override string Title => "مخزون قطع الغيار";
        public override string Description => "رصيد كل قطعة الآن: الكمية والحد الأدنى ومتوسط الكلفة والقيمة، مع ما نزل تحت حده";
        public override string Permission => "ExportSparePartStockReport";

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            var filters = await DepartmentFilterAsync(viewer, ct);
            filters.Add(Select(Below, "تحت الحد الأدنى", YesOnly("تحت الحد الأدنى فقط")));
            filters.Add(Text(Name, "القطعة", "جزء من الاسم أو رقم القطعة"));
            return filters;
        }

        public override Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var f = run.Filters;
            var query = Parts(run.Viewer);
            if (f.Int(Department) is int department) query = query.Where(p => p.DepartmentId == department);
            if (f.Text(Below) == "1") query = query.Where(p => p.MinQuantity > 0 && p.Quantity < p.MinQuantity);
            if (Blank(f.Text(Name)) is string name) query = query.Where(p => p.Name.Contains(name) || p.PartNumber.Contains(name));

            var rows = query.OrderBy(p => p.Name).Select(p => new
            {
                p.Name,
                p.PartNumber,
                Department = p.Department.Name,
                p.Unit,
                p.Quantity,
                p.MinQuantity,
                p.AverageCost
            });

            ReportColumnDto[] columns =
            [
                Col("القطعة"), Col("رقم القطعة"), Col("القسم", print: false), Col("الوحدة"), Col("الكمية", Ct.Decimal),
                Col("الحد الأدنى", Ct.Decimal), Col("متوسط الكلفة", Ct.Money), Col("القيمة", Ct.Money, sum: true), Col("تحت الحد")
            ];
            return QueryAsync(rows, run, columns, x => new object?[]
            {
                x.Name, Blank(x.PartNumber), x.Department, Blank(x.Unit), x.Quantity, x.MinQuantity, x.AverageCost,
                Math.Round(x.Quantity * x.AverageCost, 2), x.MinQuantity > 0 && x.Quantity < x.MinQuantity ? "نعم" : null
            }, ct);
        }
    }
}
