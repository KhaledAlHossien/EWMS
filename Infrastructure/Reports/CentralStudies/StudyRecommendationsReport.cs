using Application.Common;
using Application.DTOs.Response.Reports;
using Application.Features.CentralStudies;
using Application.Interfaces.Reports;
using Domain.Enums.CentralStudiesBranch;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Ct = Application.DTOs.Response.Reports.ReportColumnType;
using static Application.Features.Reports.ReportFilters;
using static Infrastructure.Reports.CentralStudies.StudyReportData;

namespace Infrastructure.Reports.CentralStudies
{
    /// <summary>توصيات إشعارات الرد (قبول / تعديل / غير متاح) مجمّعة حسب ما يختاره المستخدم: القسم المتابع أو الجهة أو المحافظة…</summary>
    public class StudyRecommendationsReport : ReportBase
    {
        private const string By = "by";

        public StudyRecommendationsReport(DataContext db) : base(db) { }

        public override string Key => "study-recommendations";
        public override string Title => "توصيات إشعارات الرد";
        public override string Group => "فرع الدراسات";
        public override string Description => "عدد الردود بتوصية القبول أو التعديل أو «غير متاح»، ونسبة «غير متاح»، حسب القسم المتابع أو الجهة أو المحافظة أو نوع العمل";
        public override string Permission => "ExportStudyRecommendationsReport";

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            if (Limit(viewer) == 0) return [];
            var filters = new List<ReportFilterDto>
            {
                Select(By, "التجميع حسب", [new("1", "القسم المتابع"), new("2", "الجهة المستفيدة"), new("3", "المحافظة"), new("4", "نوع العمل"), new("5", "فرع الدراسة")],
                    @default: "1", hint: "القسم المتابع إن تُرك فارغاً")
            };
            filters.AddRange(await StudyDocumentFilters.ResponseFiltersAsync(Db, viewer, ct));
            return filters;
        }

        public override async Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var items = await StudyDocumentFilters.Responses(Db, run)
                .Where(r => r.Status != StudyDocumentStatus.Draft)
                .Select(r => new
                {
                    r.Recommendation,
                    Department = r.Assignment.FollowingDepartment.Name,
                    r.Assignment.Request.MainBeneficiary,
                    r.Assignment.Request.GovernorateCode,
                    r.Assignment.Request.WorkType,
                    StudyBranch = r.Assignment.Request.StudyBranch.Name
                }).ToListAsync(ct);

            var by = run.Filters.Int(By) ?? 1;
            var rows = items.GroupBy(x => by switch
                {
                    2 => x.MainBeneficiary,
                    3 => Governorates.NameOf(x.GovernorateCode),
                    4 => StudyRules.Name(x.WorkType),
                    5 => x.StudyBranch,
                    _ => x.Department
                })
                .OrderByDescending(g => g.Count())
                .Select(g =>
                {
                    var notAvailable = g.Count(x => x.Recommendation == StudyRecommendation.NotAvailable);
                    return new object?[]
                    {
                        g.Key, g.Count(), g.Count(x => x.Recommendation == StudyRecommendation.Accept),
                        g.Count(x => x.Recommendation == StudyRecommendation.Modify), notAvailable,
                        Math.Round(100m * notAvailable / g.Count(), 1)
                    };
                }).ToList();

            ReportColumnDto[] columns =
            [
                Col(by switch { 2 => "الجهة المستفيدة", 3 => "المحافظة", 4 => "نوع العمل", 5 => "فرع الدراسة", _ => "القسم المتابع" }),
                Col("الردود", Ct.Number, sum: true), Col("قبول", Ct.Number, sum: true), Col("تعديل", Ct.Number, sum: true),
                Col("غير متاح", Ct.Number, sum: true), Col("غير متاح %", Ct.Decimal)
            ];
            return Slice(columns, rows, run);
        }
    }
}
