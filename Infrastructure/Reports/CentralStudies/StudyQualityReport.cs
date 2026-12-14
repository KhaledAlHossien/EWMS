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
    /// جولات ضبط الجودة لكل مشروع: الإحالات والإعادات وأسبابها ومدة بقائه عند الجودة. لا تُحفظ الجولات في جدول،
    /// فتُقرأ من سجل الدراسة بعنوان السطر الذي تكتبه أوامرها (ReferToQuality / ReturnFromQuality / ApproveQuality) — غيّرها معاً.
    /// حدّ المشاريع (StudyProjectScope).
    /// </summary>
    public class StudyQualityReport : ReportBase
    {
        private const string Returned = "returned";
        internal const string ReferPrefix = "أحال المشروع", ReturnPrefix = "أعاد ضبط الجودة", ApprovePrefix = "اعتمد ضبط الجودة";

        public StudyQualityReport(DataContext db) : base(db) { }

        public override string Key => "study-quality";
        public override string Title => "جولات ضبط الجودة";
        public override string Group => "فرع الدراسات";
        public override string Description => "المشاريع التي أُحيلت إلى ضبط الجودة: عدد الإحالات والإعادات وآخر سبب إعادة، وأيام بقائها عند الجودة وتاريخ الاعتماد";
        public override string Permission => "ExportStudyQualityReport";
        public override bool Landscape => true;

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            if (Limit(viewer) == 0) return [];
            var filters = Period(YearStart, YearEnd).ToList();
            filters.AddRange(await BranchFiltersAsync(Db, viewer, ct));
            filters.Add(Select(Returned, "أُعيدت من الجودة", YesOnly("مرة على الأقل")));
            return filters;
        }

        public override async Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var f = run.Filters;
            var projects = StudyProjectScope.Filter(StudyProjectScope.Projects(Db, run.Viewer), f).Where(p => p.QualityReferredAt != null);
            var heads = await projects.OrderBy(p => p.Code).Select(p => new
            {
                p.Id,
                p.RequestId,
                p.Code,
                p.Name,
                p.Request.StudyBranch.Track,
                p.Status,
                p.QualityPhase,
                p.QualityApprovedAt,
                p.QualityReturnReason,
                Approver = p.QualityApprovedBy != null ? p.QualityApprovedBy.FullName : null
            }).ToListAsync(ct);
            var ids = projects.Select(p => p.Id);
            var events = (await Db.StudyActivityLogs.AsNoTracking()
                    .Where(l => l.EntityType == StudyEntityType.Project && ids.Contains(l.EntityId)
                        && ((l.Action == StudyLogAction.Submitted && l.Title.StartsWith(ReferPrefix))
                            || (l.Action == StudyLogAction.Rejected && l.Title.StartsWith(ReturnPrefix))
                            || (l.Action == StudyLogAction.Approved && l.Title.StartsWith(ApprovePrefix))))
                    .Select(l => new { l.EntityId, l.Action, l.CreatedAt }).ToListAsync(ct))
                .ToLookup(l => l.EntityId);

            var from = f.Date(From);
            var to = f.EndOfDay(To);
            var returnedOnly = f.Int(Returned) == 1;
            var rows = new List<object?[]>();
            foreach (var p in heads)
            {
                var list = events[p.Id].OrderBy(e => e.CreatedAt).ToList();
                var referrals = list.Where(e => e.Action == StudyLogAction.Submitted).ToList();
                var returns = list.Count(e => e.Action == StudyLogAction.Rejected);
                var first = referrals.FirstOrDefault()?.CreatedAt;
                // الفترة على أول إحالة
                if (first != null && ((from != null && first < from) || (to != null && first > to))) continue;
                if (returnedOnly && returns == 0) continue;
                // أيام عند الجودة: من كل إحالة إلى الإعادة أو الاعتماد التالي، والجولة المفتوحة إلى الآن
                double days = 0;
                DateTime? open = null;
                foreach (var e in list)
                {
                    if (e.Action == StudyLogAction.Submitted) open ??= e.CreatedAt;
                    else if (open != null) { days += (e.CreatedAt - open.Value).TotalDays; open = null; }
                }
                if (open != null && p.QualityPhase == StudyQualityPhase.QualityControl) days += (DateTime.Now - open.Value).TotalDays;
                rows.Add([
                    p.Code, p.Name, StudyRules.Name(p.Track), StudyRules.Name(p.Status),
                    p.Status == StudyProjectStatus.Completed ? "سُلِّم" : StudyRules.Name(p.QualityPhase),
                    referrals.Count, returns, returns > 0 ? p.QualityReturnReason : null, first?.Date,
                    Math.Round((decimal)days, 1), p.QualityApprovedAt?.Date, p.Approver
                ]);
            }

            ReportColumnDto[] columns =
            [
                Col("الكود"), Col("المشروع"), Col("المسار", print: false), Col("الحالة", print: false), Col("الخطوة"),
                Col("الإحالات", Ct.Number, sum: true), Col("الإعادات", Ct.Number, sum: true), Col("آخر سبب إعادة"),
                Col("أول إحالة", Ct.Date), Col("أيام عند الجودة", Ct.Decimal), Col("تاريخ الاعتماد", Ct.Date), Col("اعتمده", print: false)
            ];
            return Slice(columns, rows, run);
        }
    }
}
