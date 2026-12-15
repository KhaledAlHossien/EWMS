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
    /// <summary>
    /// المشاريع المسلّمة ومدة دورة الدراسة: تواريخ الطلب وإنشاء المشروع واعتماد الجودة والجدول الزمني للتنفيذ والطباعة والأرشفة والتسليم،
    /// والمدد بينها، وموقّعو التسليم. حدّ المشاريع (StudyProjectScope).
    /// </summary>
    public class StudyDeliveredProjectsReport : ReportBase
    {
        public StudyDeliveredProjectsReport(DataContext db) : base(db) { }

        public override string Key => "study-delivered";
        public override string Title => "المشاريع المسلّمة ومدة الدراسة";
        public override string Group => "فرع الدراسات";
        public override string Description => "المشاريع المكتملة بتواريخ كل خطوة من الطلب حتى التسليم، والمدة قبل المشروع ومدة التنفيذ والمدة الكلية، ومن أكّد التسليم";
        public override string Permission => "ExportStudyDeliveredReport";
        public override bool Landscape => true;

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            if (Limit(viewer) == 0) return [];
            var filters = Period(YearStart, YearEnd).ToList();
            filters.AddRange(await BranchFiltersAsync(Db, viewer, ct));
            filters.Add(GovernorateFilter());
            filters.Add(WorkTypeFilter());
            return filters;
        }

        public override async Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var f = run.Filters;
            var projects = StudyProjectScope.Filter(StudyProjectScope.Projects(Db, run.Viewer), f).Where(p => p.Status == StudyProjectStatus.Completed);
            if (f.Date(From) is DateTime from) projects = projects.Where(p => p.ActualEndDate >= from);
            if (f.EndOfDay(To) is DateTime to) projects = projects.Where(p => p.ActualEndDate <= to);

            var heads = await projects.OrderBy(p => p.ActualEndDate).Select(p => new
            {
                p.Id,
                p.Code,
                p.Name,
                StudyBranch = p.Request.StudyBranch.Name,
                p.Request.MainBeneficiary,
                p.Request.RequestDate,
                p.CreatedAt,
                p.QualityApprovedAt,
                p.ScheduleSubmittedAt,
                p.ArchivedAt,
                p.ActualEndDate,
                p.PlannedEndDate,
                HandedOverBy = p.HandedOverBy != null ? p.HandedOverBy.FullName : null,
                p.HandedOverAt
            }).ToListAsync(ct);
            var ids = projects.Select(p => p.Id);
            var signers = (await Db.StudyApprovals.AsNoTracking().Where(a => a.ProjectId != null && ids.Contains(a.ProjectId.Value) && a.DecidedAt != null)
                    .OrderBy(a => a.SortOrder)
                    .Select(a => new { ProjectId = a.ProjectId!.Value, a.SignerRole, Signer = a.Signer != null ? a.Signer.FullName : null, a.DecidedAt })
                    .ToListAsync(ct))
                .ToLookup(a => a.ProjectId);

            static int? Days(DateTime? a, DateTime? b) => a is DateTime x && b is DateTime y ? (y.Date - x.Date).Days : null;
            var rows = heads.Select(p => new object?[]
            {
                p.Code, p.Name, p.StudyBranch, p.MainBeneficiary, p.RequestDate.Date, p.CreatedAt.Date, p.QualityApprovedAt?.Date,
                p.ScheduleSubmittedAt?.Date, p.ArchivedAt?.Date, p.ActualEndDate?.Date,
                Days(p.RequestDate, p.CreatedAt), Days(p.CreatedAt, p.ActualEndDate), Days(p.RequestDate, p.ActualEndDate),
                Days(p.PlannedEndDate, p.ActualEndDate),
                // منذ 2026-12-10 تأكيد واحد (الديوان أو التنسيق)؛ ما سُلّم قبله بتواقيعه
                p.HandedOverAt != null ? $"أكّده: {p.HandedOverBy ?? "—"} ({p.HandedOverAt:yyyy-MM-dd})"
                    : string.Join("، ", signers[p.Id].Select(s => $"{StudyRules.Name(s.SignerRole)}: {s.Signer ?? "—"} ({s.DecidedAt:yyyy-MM-dd})"))
            }).ToList();

            ReportColumnDto[] columns =
            [
                Col("الكود"), Col("المشروع"), Col("فرع الدراسة", print: false), Col("الجهة المستفيدة", print: false),
                Col("تاريخ الطلب", Ct.Date), Col("إنشاء المشروع", Ct.Date), Col("اعتماد الجودة", Ct.Date, print: false),
                Col("الجدول الزمني للتنفيذ", Ct.Date, print: false), Col("الطباعة والأرشفة", Ct.Date, print: false), Col("التسليم", Ct.Date),
                Col("قبل المشروع (يوم)", Ct.Number), Col("التنفيذ (يوم)", Ct.Number), Col("المدة الكلية (يوم)", Ct.Number),
                Col("عن النهاية المخططة (يوم)", Ct.Number), Col("مؤكّد التسليم", print: false)
            ];
            return Slice(columns, rows, run);
        }
    }
}
