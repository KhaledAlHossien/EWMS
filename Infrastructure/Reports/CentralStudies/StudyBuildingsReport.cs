using Application.Common;
using Application.DTOs.Response.Reports;
using Application.Features.CentralStudies;
using Application.Interfaces.Reports;
using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Ct = Application.DTOs.Response.Reports.ReportColumnType;
using static Application.Features.Reports.ReportFilters;
using static Infrastructure.Reports.CentralStudies.StudyReportData;

namespace Infrastructure.Reports.CentralStudies
{
    /// <summary>
    /// مباني إشعارات الرد: سطر لكل مبنى بنوعه ورمزه ووظيفته ومساحته وتكراره، وسعر المتر وكلفته من بند التكلفة المقابل له
    /// (بند واحد لكل مبنى بالترتيب: النوع ثم ترتيب السطر — StudyResponseBuildings)، بعملة الرد ومعادلها بالليرة.
    /// </summary>
    public class StudyBuildingsReport : ReportBase
    {
        private const string BuildingType = "buildingType", Function = "function";

        public StudyBuildingsReport(DataContext db) : base(db) { }

        public override string Key => "study-buildings";
        public override string Title => "مباني الدراسات وكلفة المتر";
        public override string Group => "فرع الدراسات";
        public override string Description => "كل مبنى في إشعارات الرد: نوعه ووظيفته ومساحته وتكراره وسعر المتر المربع وكلفته";
        public override string Permission => "ExportStudyBuildingsReport";
        public override bool Landscape => true;

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            if (Limit(viewer) == 0) return [];
            var filters = await StudyDocumentFilters.ResponseFiltersAsync(Db, viewer, ct);
            filters.Add(Select(BuildingType, "نوع البناء", Enum.GetValues<StudyBuildingType>().Select(b => new ReportOptionDto(((int)b).ToString(), StudyRules.Name(b)))));
            filters.Add(Text(Function, "الوظيفة", "جزء من الوظيفة، مثل «مدرسة»"));
            return filters;
        }

        public override async Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var f = run.Filters;
            var responses = StudyDocumentFilters.Responses(Db, run);
            var heads = await responses.Select(r => new
            {
                r.Id,
                r.ResponseNumber,
                r.ResponseDate,
                r.Assignment.ProjectCode,
                r.Assignment.Request.MainBeneficiary,
                r.Assignment.Request.GovernorateCode,
                r.CostsInUsd,
                r.UsdToSypRate
            }).ToDictionaryAsync(r => r.Id, ct);
            var ids = responses.Select(r => r.Id);
            var details = (await Db.Set<ResponseBuildingDetail>().AsNoTracking().Where(d => ids.Contains(d.ResponseId))
                    .Select(d => new { d.ResponseId, d.BuildingType, d.SortOrder, d.Code, d.Function, d.Area, d.Repetitions, d.Note }).ToListAsync(ct))
                .ToLookup(d => d.ResponseId);
            var costs = (await Db.ResponseCostItems.AsNoTracking().Where(c => ids.Contains(c.ResponseId))
                    .Select(c => new { c.ResponseId, c.SortOrder, c.UnitPrice, c.Quantity, c.Repetitions }).ToListAsync(ct))
                .ToLookup(c => c.ResponseId);

            int? type = f.Int(BuildingType);
            var function = Blank(f.Text(Function));
            var rows = new List<object?[]>();
            foreach (var head in heads.Values.OrderBy(h => h.ResponseDate).ThenBy(h => h.Id))
            {
                var ordered = details[head.Id].OrderBy(d => d.BuildingType).ThenBy(d => d.SortOrder).ToList();
                var items = costs[head.Id].OrderBy(c => c.SortOrder).ToList();
                for (var i = 0; i < ordered.Count; i++)
                {
                    var d = ordered[i];
                    if (type != null && (int)d.BuildingType != type) continue;
                    if (function != null && !d.Function.Contains(function, StringComparison.OrdinalIgnoreCase)) continue;
                    var item = i < items.Count ? items[i] : null;
                    decimal? cost = item == null ? null : item.Quantity * item.UnitPrice * item.Repetitions;
                    decimal? syp = cost == null ? null : !head.CostsInUsd ? cost : head.UsdToSypRate is decimal rate ? cost * rate : null;
                    rows.Add([
                        head.ResponseNumber, head.ResponseDate.Date, head.ProjectCode, head.MainBeneficiary, Governorates.NameOf(head.GovernorateCode),
                        StudyRules.Name(d.BuildingType), d.Code, d.Function, d.Area, d.Repetitions, d.Area * d.Repetitions,
                        head.CostsInUsd ? "دولار" : "ليرة", item?.UnitPrice, cost, syp, d.Note
                    ]);
                }
            }

            ReportColumnDto[] columns =
            [
                Col("رقم الرد"), Col("تاريخ الرد", Ct.Date, print: false), Col("كود المشروع"), Col("الجهة المستفيدة"), Col("المحافظة", print: false),
                Col("نوع البناء"), Col("الرمز"), Col("الوظيفة"), Col("مساحة المبنى م²", Ct.Decimal), Col("التكرار", Ct.Number, sum: true),
                Col("المساحة الكاملة م²", Ct.Decimal, sum: true), Col("العملة"), Col("سعر المتر", Ct.Decimal),
                Col("الكلفة (بعملة الرد)", Ct.Decimal), Col("الكلفة بالليرة", Ct.Money, sum: true), Col("ملاحظة", print: false)
            ];
            return Slice(columns, rows, run);
        }
    }
}
