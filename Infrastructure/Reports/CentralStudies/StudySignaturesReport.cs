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
    /// مدة التواقيع: لكل مستند وصفة توقيع عدد القرارات في الفترة ومتوسط انتظارها وأطوله، والمعلّق الآن وأقدمه — حدّ صفحات الدراسات.
    /// بداية انتظار السطر = قرار السطر الذي قبله في المستند نفسه، أو آخر إرسال للمستند قبله (سجل الدراسة)، وللتسليم تأكيد الطباعة والأرشفة.
    /// إعادة الإرسال تستبدل سطور التواقيع، فالمحسوب جولة التوقيع الأخيرة لكل مستند.
    /// </summary>
    public class StudySignaturesReport : ReportBase
    {
        private const string Document = "document";

        public StudySignaturesReport(DataContext db) : base(db) { }

        public override string Key => "study-signatures";
        public override string Title => "مدة التواقيع على مستندات الدراسات";
        public override string Group => "فرع الدراسات";
        public override string Description => "لكل مستند وصفة توقيع: القرارات في الفترة ومتوسط مدة الانتظار وأطولها، والمستندات المعلّقة الآن وأقدمها";
        public override string Permission => "ExportStudySignaturesReport";
        public override bool Landscape => true;

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            if (Limit(viewer) == 0) return [];
            var filters = Period(YearStart, YearEnd).ToList();
            filters.AddRange(await BranchFiltersAsync(Db, viewer, ct));
            filters.Add(Select(Document, "المستند", Enum.GetValues<SignOwner>().Select(o => new ReportOptionDto(((int)o).ToString(), Name(o)))));
            return filters;
        }

        public override async Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var f = run.Filters;
            var requests = Apply(Requests(Db, run.Viewer), f);
            var signs = await Signs(Db, requests).ToListAsync(ct);
            if (f.Int(Document) is int document) signs = signs.Where(s => (int)s.Owner == document).ToList();

            var ids = requests.Select(r => r.Id);
            var submitted = (await Db.StudyActivityLogs.AsNoTracking()
                    .Where(l => ids.Contains(l.RequestId) && l.Action == StudyLogAction.Submitted)
                    .Select(l => new { l.EntityType, l.EntityId, l.CreatedAt }).ToListAsync(ct))
                .ToLookup(l => (l.EntityType, l.EntityId), l => l.CreatedAt);

            DateTime? StartOf(Sign s, IEnumerable<Sign> sameOwner)
            {
                var until = s.DecidedAt ?? DateTime.Now;
                var previous = sameOwner.Where(o => o.SortOrder < s.SortOrder && o.DecidedAt != null).Max(o => o.DecidedAt);
                var sends = submitted[(EntityOf(s.Owner), s.OwnerId)].Where(t => t <= until).ToList();
                DateTime? sent = s.Owner is SignOwner.Project or SignOwner.Schedule or SignOwner.Quality ? s.SentAt : sends.Count == 0 ? null : sends.Max();
                if (previous == null) return sent;
                if (sent == null) return previous;
                return previous > sent ? previous : sent;
            }

            var from = f.Date(From);
            var to = f.EndOfDay(To);
            var waitingNow = CurrentlyWaiting(signs).ToHashSet();
            var measured = new List<(SignOwner Owner, StudySignerRole Role, bool Pending, StudyDecision Decision, double? Days)>();
            foreach (var group in signs.GroupBy(s => (s.Owner, s.OwnerId)))
            {
                foreach (var s in group)
                {
                    var pending = waitingNow.Contains(s);
                    if (!pending && (s.DecidedAt == null || s.Decision == StudyDecision.Pending)) continue;
                    if (!pending && ((from != null && s.DecidedAt < from) || (to != null && s.DecidedAt > to))) continue;
                    var start = StartOf(s, group);
                    double? days = start == null ? null : Math.Max(0, ((s.DecidedAt ?? DateTime.Now) - start.Value).TotalDays);
                    measured.Add((s.Owner, s.Role, pending, s.Decision, days));
                }
            }

            var rows = measured
                .GroupBy(m => (m.Owner, m.Role))
                .OrderBy(g => g.Key.Owner).ThenBy(g => g.Key.Role)
                .Select(g =>
                {
                    var decided = g.Where(m => !m.Pending).ToList();
                    var decidedDays = decided.Where(m => m.Days != null).Select(m => m.Days!.Value).ToList();
                    var pendingDays = g.Where(m => m.Pending && m.Days != null).Select(m => m.Days!.Value).ToList();
                    return new object?[]
                    {
                        Name(g.Key.Owner), StudyRules.Name(g.Key.Role), decided.Count,
                        decided.Count(m => m.Decision is StudyDecision.Approved or StudyDecision.ApprovedWithNotes),
                        decided.Count(m => m.Decision == StudyDecision.Rejected),
                        decidedDays.Count == 0 ? null : Math.Round((decimal)decidedDays.Average(), 1),
                        decidedDays.Count == 0 ? null : Math.Round((decimal)decidedDays.Max(), 1),
                        g.Count(m => m.Pending),
                        pendingDays.Count == 0 ? null : (int)Math.Floor(pendingDays.Max())
                    };
                }).ToList();

            ReportColumnDto[] columns =
            [
                Col("المستند"), Col("صفة التوقيع"), Col("قرارات في الفترة", Ct.Number, sum: true), Col("موافقة", Ct.Number, sum: true),
                Col("رفض", Ct.Number, sum: true), Col("متوسط الانتظار (يوم)", Ct.Decimal), Col("أطول انتظار (يوم)", Ct.Decimal),
                Col("معلّق الآن", Ct.Number, sum: true), Col("أقدم معلّق (يوم)", Ct.Number)
            ];
            return Slice(columns, rows, run);
        }
    }
}
