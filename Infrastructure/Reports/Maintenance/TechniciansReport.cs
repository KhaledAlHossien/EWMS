using Application.Common;
using Application.DTOs.Response.Reports;
using Application.Interfaces.Reports;
using Domain.Enums.Maintenance;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Ct = Application.DTOs.Response.Reports.ReportColumnType;

namespace Infrastructure.Reports.Maintenance
{
    /// <summary>أداء الفنيين: طلبات كل فني المسجّلة في الفترة حسب مرحلتها، ومتوسط مدة الإصلاح وكلفة القطع</summary>
    public class TechniciansReport : MaintenanceReportBase
    {
        public TechniciansReport(DataContext db) : base(db) { }

        public override string Key => "technicians";
        public override string Title => "أداء الفنيين";
        public override string Description => "لكل فني: طلبات الفترة، الجديدة أو قيد العمل، الجاهزة أو المسلّمة، غير القابلة للصيانة، متوسط مدة الإصلاح وكلفة القطع";
        public override string Permission => "ExportTechniciansReport";

        public override Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct) => CommonFiltersAsync(viewer, ct);

        public override async Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var requests = await Requests(run).Select(r => new
            {
                r.UserId,
                Technician = r.User.FullName,
                Department = r.User.Department != null ? r.User.Department.Name : null,
                r.MaintenanceRequestStatus.Stage,
                r.StartedAt,
                r.CompletedAt,
                Parts = Db.MaintenanceRequestParts.Where(p => p.MaintenanceRequestId == r.Id).Sum(p => (decimal?)(p.Quantity * p.UnitCost)) ?? 0m
            }).ToListAsync(ct);

            var rows = requests.GroupBy(r => new { r.UserId, r.Technician, r.Department })
                .Select(g =>
                {
                    var durations = g.Select(r => RepairDays(r.StartedAt, r.CompletedAt)).Where(d => d != null).Select(d => d!.Value).ToList();
                    return new
                    {
                        g.Key.Technician,
                        Row = new object?[]
                        {
                            g.Key.Technician, g.Key.Department, g.Count(),
                            g.Count(r => r.Stage is MaintenanceStage.New or MaintenanceStage.InProgress),
                            g.Count(r => r.Stage is MaintenanceStage.Ready or MaintenanceStage.Delivered),
                            g.Count(r => r.Stage == MaintenanceStage.NotRepairable),
                            durations.Count == 0 ? null : Math.Round(durations.Average(), 1),
                            g.Sum(r => r.Parts)
                        }
                    };
                })
                .OrderByDescending(x => (int)x.Row[2]!).ThenBy(x => x.Technician)
                .Select(x => x.Row).ToList();

            ReportColumnDto[] columns =
            [
                Col("الفني"), Col("القسم"), Col("الطلبات", Ct.Number, sum: true), Col("جديدة أو قيد العمل", Ct.Number, sum: true),
                Col("جاهزة أو مسلّمة", Ct.Number, sum: true), Col("غير قابلة للصيانة", Ct.Number, sum: true),
                Col("متوسط أيام الإصلاح", Ct.Decimal), Col("كلفة القطع", Ct.Money, sum: true)
            ];
            return Slice(columns, rows, run);
        }
    }
}
