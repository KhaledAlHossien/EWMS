using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.DTOs.Response.Reports;
using Application.Features.EngineeringSupervision.Indicators;
using Application.Interfaces.Reports;
using Infrastructure.Persistence.Data;
using Ct = Application.DTOs.Response.Reports.ReportColumnType;
using static Application.Features.Reports.ReportFilters;

namespace Infrastructure.Reports.EngineeringSupervision
{
    /// <summary>صفحة المؤشرات جدولاً: سطر لكل مؤشر، ثم سطر لكل بند من توزعه</summary>
    public class SupervisionIndicatorsReport : SupervisionReport
    {
        private readonly SupervisionIndicatorSupport _indicators;

        public SupervisionIndicatorsReport(DataContext db, SupervisionIndicatorSupport indicators) : base(db) => _indicators = indicators;

        public override string Key => "supervision-indicators";
        public override string Title => "مؤشرات التعاقد";
        public override string Description => "مؤشرات الطرح والعقود والمقاولين والوثائق والأداء في فترة تختارها، مقارنةً بالفترة التي قبلها";
        public override string Permission => "ExportSupervisionIndicatorsReport";
        public override bool Landscape => false;

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            var month = SupervisionPeriod.CurrentMonth(DateTime.Today);
            List<ReportFilterDto> filters = [Date(From, "من تاريخ", month.From, required: true), Date(To, "إلى تاريخ", month.To, required: true)];
            filters.AddRange(await ScopeFiltersAsync(viewer, ct));
            filters.Add(PathFilter());
            filters.Add(await PartyFilterAsync(viewer, ct));
            filters.Add(await ContractorFilterAsync(viewer, ct, bids: true));
            return filters;
        }

        public override async Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var f = run.Filters;
            var (from, to) = (f.Date(From)!.Value, f.Date(To)!.Value);
            if (new SupervisionPeriod(from, to).Days > SupervisionPeriod.MaxDays) throw new InvalidOperationException(SupervisionPeriod.TooLong);
            var result = await _indicators.BuildAsync(new SupervisionIndicatorFilterDto
            {
                From = from,
                To = to,
                BranchId = f.Int(Branch),
                ProjectId = f.Int(Project),
                Path = f.Int(Path),
                ContractorId = f.Int(Contractor),
                RequestingParty = f.Text(Party)
            }, run.Viewer);

            var rows = result.Sections.SelectMany(s => s.Indicators.SelectMany(i => Rows(s.Title, i))).ToList();
            return Build(run, rows, null,
            [
                new(Col("القسم"), r => r.Section),
                new(Col("المؤشر"), r => r.Indicator),
                new(Col("البند"), r => r.Item),
                new(Col("الوحدة"), r => r.Unit),
                new(Col("القيمة", Ct.Decimal), r => r.Value),
                new(Col($"الفترة السابقة ({result.PreviousFrom:yyyy/MM/dd} – {result.PreviousTo:yyyy/MM/dd})", Ct.Decimal), r => r.Previous),
                new(Col("التغيّر %", Ct.Decimal), r => r.Change)
            ]);
        }

        private sealed record Row(string Section, string Indicator, string? Item, string? Unit, decimal? Value, decimal? Previous, decimal? Change);

        private static IEnumerable<Row> Rows(string section, SupervisionIndicatorDto i)
        {
            var label = i.IsSnapshot ? $"{i.Label} (الآن)" : i.Label;
            var unit = i.Unit switch
            {
                SupervisionIndicatorRules.Amount => i.CurrencyName,
                SupervisionIndicatorRules.Percent => i.CurrencyName is string currency ? $"% ({currency})" : "%",
                SupervisionIndicatorRules.Days => "يوم (متوسط)",
                _ => "عدد"
            };
            yield return new(section, label, null, unit, i.Value, i.Previous, i.ChangePercent);
            foreach (var item in i.Items)
                // توزع نسبة: أعداد حُسبت منها
                yield return new(section, label, item.Label, i.Unit == SupervisionIndicatorRules.Percent ? "عدد" : unit, item.Value, item.Previous, SupervisionIndicatorRules.Change(item.Value, item.Previous));
        }
    }
}
