using Application.Common;
using Application.DTOs.Response.Reports;
using Application.Features.CentralStudies;
using Application.Features.CentralStudies.DiwanTransactions;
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
    /// معاملات الديوان: جولاتها وقرارات الإدارة المركزية ومدة ردها (من تاريخ الصادر إلى تاريخ الرد في كل جولة) والتعديلات المطلوبة.
    /// الجولات المحالة من StudyDiwanRounds، والجولة الجارية غير المحالة من المعاملة نفسها.
    /// </summary>
    public class StudyDiwanReport : ReportBase
    {
        private const string Stage = "stage", Decision = "decision";

        public StudyDiwanReport(DataContext db) : base(db) { }

        public override string Key => "study-diwan";
        public override string Title => "معاملات الديوان ومدة الرد المركزي";
        public override string Group => "فرع الدراسات";
        public override string Description => "معاملات الديوان بجولاتها: الصادر والرد المركزي ومدته بالأيام، والموافقات والرفض، والتعديل المطلوب بعد الرفض";
        public override string Permission => "ExportStudyDiwanReport";
        public override bool Landscape => true;

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            if (Limit(viewer) == 0) return [];
            var filters = Period(YearStart, YearEnd).ToList();
            filters.AddRange(await BranchFiltersAsync(Db, viewer, ct));
            filters.Add(Select(Stage, "المرحلة", Enum.GetValues<StudyDiwanStage>().Select(s => new ReportOptionDto(((int)s).ToString(), StudyRules.Name(s)))));
            filters.Add(Select(Decision, "فيها رفض مركزي", YesOnly("رُفضت مرة على الأقل")));
            return filters;
        }

        public override async Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var f = run.Filters;
            var requestIds = Apply(Requests(Db, run.Viewer), f).Select(r => r.Id);
            var query = Db.StudyDiwanTransactions.AsNoTracking().Where(t => requestIds.Contains(t.Response.Assignment.RequestId));
            // الفترة على تاريخ أول صادر (الجولة الأولى، أو المعاملة إن لم تُحَل بعد)
            if (f.Date(From) is DateTime from)
                query = query.Where(t => (Db.StudyDiwanRounds.Where(r => r.TransactionId == t.Id).Min(r => (DateTime?)r.DispatchDate) ?? t.DispatchDate) >= from);
            if (f.EndOfDay(To) is DateTime to)
                query = query.Where(t => (Db.StudyDiwanRounds.Where(r => r.TransactionId == t.Id).Min(r => (DateTime?)r.DispatchDate) ?? t.DispatchDate) <= to);
            if (f.Int(Stage) is int stage) query = query.Where(t => (int)t.Stage == stage);
            if (f.Int(Decision) == 1)
                query = query.Where(t => Db.StudyDiwanRounds.Any(r => r.TransactionId == t.Id && r.CentralDecision == StudyDiwanDecision.Rejected));

            var items = await query.OrderBy(t => t.Id).Select(t => new
            {
                t.Id,
                t.TransactionNumber,
                t.Response.ResponseNumber,
                t.Response.Assignment.ProjectCode,
                t.Response.Assignment.Request.MainBeneficiary,
                t.Stage,
                t.DispatchNumber,
                t.DispatchDate,
                t.ReplyNumber,
                t.ReplyIsVerbal,
                t.ReplyDate
            }).ToListAsync(ct);
            var ids = query.Select(t => t.Id);
            var rounds = (await Db.StudyDiwanRounds.AsNoTracking().Where(r => ids.Contains(r.TransactionId))
                    .Select(r => new { r.TransactionId, r.RoundNumber, r.DispatchDate, r.ReplyDate, r.CentralDecision, r.RevisionKind })
                    .ToListAsync(ct))
                .ToLookup(r => r.TransactionId);

            var rows = items.Select(t =>
            {
                var done = rounds[t.Id].OrderBy(r => r.RoundNumber).ToList();
                var last = done.LastOrDefault();
                var waits = done.Select(r => (double)(r.ReplyDate.Date - r.DispatchDate.Date).Days).ToList();
                var revision = done.LastOrDefault(r => r.RevisionKind != null)?.RevisionKind;
                return new object?[]
                {
                    t.TransactionNumber, t.ResponseNumber, t.ProjectCode, t.MainBeneficiary, StudyRules.Name(t.Stage), done.Count,
                    done.FirstOrDefault()?.DispatchDate.Date ?? t.DispatchDate.Date, t.DispatchNumber,
                    t.ReplyIsVerbal ? StudyDiwanTransactionSupport.VerbalReplyName : t.ReplyNumber, t.ReplyDate?.Date,
                    last == null ? null : (last.ReplyDate.Date - last.DispatchDate.Date).Days,
                    waits.Count == 0 ? null : Math.Round((decimal)waits.Average(), 1),
                    done.Count(r => r.CentralDecision == StudyDiwanDecision.Approved), done.Count(r => r.CentralDecision == StudyDiwanDecision.Rejected),
                    last == null ? null : StudyRules.Name(last.CentralDecision), revision is StudyDiwanRevision k ? StudyRules.Name(k) : null
                };
            }).ToList();

            ReportColumnDto[] columns =
            [
                Col("رقم المعاملة"), Col("رقم الرد"), Col("كود المشروع"), Col("الجهة المستفيدة", print: false), Col("المرحلة"),
                Col("الجولات المحالة", Ct.Number, sum: true), Col("أول صادر", Ct.Date), Col("رقم الصادر الحالي", print: false),
                Col("رقم الرد المركزي الحالي", print: false), Col("تاريخ الرد الحالي", Ct.Date, print: false),
                Col("مدة الرد الأخير (يوم)", Ct.Number), Col("متوسط مدة الرد (يوم)", Ct.Decimal),
                Col("موافقات", Ct.Number, sum: true), Col("رفض", Ct.Number, sum: true), Col("آخر قرار"), Col("آخر تعديل مطلوب")
            ];
            return Slice(columns, rows, run);
        }
    }
}
