using Application.Common;
using Application.DTOs.Response.Reports;
using Application.Interfaces.Reports;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Ct = Application.DTOs.Response.Reports.ReportColumnType;
using static Infrastructure.Reports.CentralStudies.StudyReportData;

namespace Infrastructure.Reports.CentralStudies
{
    /// <summary>الموارد المقدّرة في إشعارات الرد: المهندسون لكل اختصاص والموارد اللوجستية، مجموعةً على كل الردود في الحد</summary>
    public class StudyResourcesReport : ReportBase
    {
        public StudyResourcesReport(DataContext db) : base(db) { }

        public override string Key => "study-resources";
        public override string Title => "الكوادر والموارد المقدّرة";
        public override string Group => "فرع الدراسات";
        public override string Description => "مجموع المهندسين المقدّرين لكل اختصاص والموارد اللوجستية في إشعارات الرد، وعدد الردود التي طلبتها ومتوسطها";
        public override string Permission => "ExportStudyResourcesReport";

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct) =>
            Limit(viewer) == 0 ? [] : await StudyDocumentFilters.ResponseFiltersAsync(Db, viewer, ct);

        public override async Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var ids = StudyDocumentFilters.Responses(Db, run).Select(r => r.Id);
            var staff = await Db.ResponseStaffEstimates.AsNoTracking().Where(s => ids.Contains(s.ResponseId))
                .GroupBy(s => s.Discipline.Name)
                .Select(g => new { Name = g.Key, Responses = g.Select(s => s.ResponseId).Distinct().Count(), Total = (decimal)g.Sum(s => s.StaffCount) })
                .ToListAsync(ct);
            var logistics = (await Db.ResponseLogisticItems.AsNoTracking().Where(l => ids.Contains(l.ResponseId))
                    .Select(l => new { l.ResponseId, l.Item, l.Quantity }).ToListAsync(ct))
                .GroupBy(l => l.Item.Trim(), StringComparer.OrdinalIgnoreCase)
                .Select(g => new { Name = g.First().Item.Trim(), Responses = g.Select(l => l.ResponseId).Distinct().Count(), Total = g.Sum(l => l.Quantity) });

            var rows = staff.OrderByDescending(s => s.Total)
                .Select(s => new object?[] { "كادر هندسي", s.Name, s.Responses, s.Total, Math.Round(s.Total / s.Responses, 2) })
                .Concat(logistics.OrderByDescending(l => l.Total)
                    .Select(l => new object?[] { "مورد لوجستي", l.Name, l.Responses, l.Total, Math.Round(l.Total / l.Responses, 2) }))
                .ToList();

            ReportColumnDto[] columns =
            [
                Col("النوع"), Col("الاختصاص أو المورد"), Col("عدد الردود", Ct.Number), Col("المجموع", Ct.Decimal), Col("المتوسط لكل رد", Ct.Decimal)
            ];
            return Slice(columns, rows, run);
        }
    }
}
