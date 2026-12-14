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
    /// سجل المخططات: كل مخطط بنوعه ورقمه وقسمه المصدر وحالته، وللمعماري عدد نسخه وآخر نسخة وآخر CDA وقراره.
    /// حدّ صفحات الدراسات (المخططات تُعرض بحد الفرع)؛ المشروع الجغرافي يُعلَّم «ورد من فرع جغرافي».
    /// </summary>
    public class StudyDrawingsReport : ReportBase
    {
        private const string Kind = "kind", Status = "status";

        public StudyDrawingsReport(DataContext db) : base(db) { }

        public override string Key => "study-drawings";
        public override string Title => "سجل مخططات المشاريع";
        public override string Group => "فرع الدراسات";
        public override string Description => "مخططات المشاريع بنوعها ورقمها والقسم المصدر وحالتها، ونسخ المخطط المعماري وآخر اعتماد مخططات (CDA) وقراره";
        public override string Permission => "ExportStudyDrawingsReport";
        public override bool Landscape => true;

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            if (Limit(viewer) == 0) return [];
            var filters = Period(YearStart, YearEnd).ToList();
            filters.AddRange(await BranchFiltersAsync(Db, viewer, ct));
            filters.Add(await StudyDocumentFilters.DepartmentAsync(Db, viewer, "القسم المصدر", ct));
            filters.Add(Select(Kind, "نوع المخطط", Enum.GetValues<DrawingKind>().Select(k => new ReportOptionDto(((int)k).ToString(), StudyRules.Name(k)))));
            filters.Add(Select(Status, "الحالة", Enum.GetValues<DrawingStatus>().Select(s => new ReportOptionDto(((int)s).ToString(), StudyRules.Name(s)))));
            return filters;
        }

        public override async Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var f = run.Filters;
            var requestIds = Apply(Requests(Db, run.Viewer), f).Select(r => r.Id);
            var query = Db.ProjectDrawings.AsNoTracking().Where(d => requestIds.Contains(d.Project.RequestId));
            if (f.Date(From) is DateTime from) query = query.Where(d => d.DrawingDate >= from);
            if (f.EndOfDay(To) is DateTime to) query = query.Where(d => d.DrawingDate <= to);
            if (f.Int(StudyDocumentFilters.Department) is int department) query = query.Where(d => d.DepartmentId == department);
            if (f.Int(Kind) is int kind) query = query.Where(d => (int)d.Kind == kind);
            if (f.Int(Status) is int status) query = query.Where(d => (int)d.Status == status);

            var drawings = await query.OrderBy(d => d.Project.Code).ThenBy(d => d.Kind).ThenBy(d => d.DrawingDate).Select(d => new
            {
                d.Id,
                d.Project.Code,
                Project = d.Project.Name,
                d.Project.Request.StudyBranch.Track,
                d.Kind,
                d.Name,
                d.DrawingNumber,
                d.DrawingDate,
                Department = d.Department.Name,
                d.Status,
                PreparedBy = d.PreparedBy.FullName,
                BasedOn = d.BasedOnVersion != null ? (int?)d.BasedOnVersion.VersionNumber : null
            }).ToListAsync(ct);
            var ids = query.Select(d => d.Id);
            var versions = (await Db.ArchitecturalVersions.AsNoTracking().Where(v => ids.Contains(v.DrawingId))
                    .Select(v => new
                    {
                        v.DrawingId,
                        v.VersionNumber,
                        v.Status,
                        Cda = v.DesignApproval != null ? v.DesignApproval.CdaNumber : null,
                        Decision = v.DesignApproval != null ? (StudyDecision?)v.DesignApproval.Decision : null
                    }).ToListAsync(ct))
                .ToLookup(v => v.DrawingId);

            var rows = drawings.Select(d =>
            {
                var list = versions[d.Id].OrderBy(v => v.VersionNumber).ToList();
                var last = list.LastOrDefault();
                var lastCda = list.LastOrDefault(v => v.Cda != null);
                return new object?[]
                {
                    d.Code, d.Project, StudyRules.Name(d.Kind), d.Name, d.DrawingNumber, d.DrawingDate.Date, d.Department, d.PreparedBy,
                    StudyRules.Name(d.Status), d.Track == StudyTrack.Coordination ? "ورد من فرع جغرافي" : "مركزي",
                    d.BasedOn is int b ? StudyRules.VersionLabel(b) : null,
                    d.Kind == DrawingKind.Architectural ? list.Count : null,
                    last == null ? null : $"{StudyRules.VersionLabel(last.VersionNumber)} — {StudyRules.Name(last.Status)}",
                    lastCda?.Cda, lastCda?.Decision is StudyDecision decision ? StudyRules.Name(decision) : null
                };
            }).ToList();

            ReportColumnDto[] columns =
            [
                Col("كود المشروع"), Col("المشروع", print: false), Col("النوع"), Col("المخطط"), Col("الرقم"), Col("التاريخ", Ct.Date),
                Col("القسم المصدر"), Col("أعدّه", print: false), Col("الحالة"), Col("المصدر", print: false), Col("مبني على", print: false),
                Col("النسخ", Ct.Number), Col("آخر نسخة"), Col("آخر CDA"), Col("قرار CDA")
            ];
            return Slice(columns, rows, run);
        }
    }
}
