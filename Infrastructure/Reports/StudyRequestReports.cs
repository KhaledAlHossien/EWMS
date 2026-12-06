using Application.Common;
using Application.DTOs.Response;
using Application.Features.CentralStudies;
using Application.Interfaces;
using Domain.Entities.CentralStudiesBranch;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using static Application.Features.Reports.ReportFilters;
using static Infrastructure.Reports.StudyReportData;
using Ct = Application.DTOs.Response.ReportColumnType;

namespace Infrastructure.Reports
{
    /// <summary>سجل طلبات الدراسة وخطوة كل دراسة في السلسلة — حدّ صفحات الدراسات (فرعه، والمؤسسة لنظرة المؤسسة)</summary>
    public class StudyRequestsReport : ReportBase
    {
        private const string Urgency = "urgency", Verbal = "verbal", Beneficiary = "beneficiary";

        public StudyRequestsReport(DataContext db) : base(db) { }

        public override string Key => "study-requests";
        public override string Title => "سجل طلبات الدراسة";
        public override string Group => "فرع الدراسات";
        public override string Description => "طلبات الدراسة في فترة: الجهة المستفيدة والمحافظة ونوع العمل، والخطوة التي بلغتها كل دراسة في السلسلة وعمرها";
        public override string Permission => "ExportStudyRequestsReport";
        public override bool Landscape => true;

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            if (Limit(viewer) == 0) return [];
            var filters = Period(YearStart, YearEnd).ToList();
            filters.AddRange(await BranchFiltersAsync(Db, viewer, ct));
            filters.Add(GovernorateFilter());
            filters.Add(WorkTypeFilter());
            filters.Add(Select(Urgency, "الاستعجال", Enum.GetValues<StudyUrgency>().Select(u => new ReportOptionDto(((int)u).ToString(), StudyRules.Name(u)))));
            filters.Add(StepFilter());
            filters.Add(Select(Verbal, "نوع الطلب", [new("1", "شفهي (بلا رقم رسمي)"), new("0", "رسمي")]));
            filters.Add(Text(Beneficiary, "الجهة المستفيدة", "جزء من الاسم"));
            return filters;
        }

        public override Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var f = run.Filters;
            var query = Apply(Requests(Db, run.Viewer), f);
            if (f.Date(From) is DateTime from) query = query.Where(r => r.RequestDate >= from);
            if (f.EndOfDay(To) is DateTime to) query = query.Where(r => r.RequestDate <= to);
            if (f.Int(Urgency) is int urgency) query = query.Where(r => (int)r.Urgency == urgency);
            if (f.Int(Verbal) is int verbal) query = query.Where(r => r.IsVerbal == (verbal == 1));
            if (f.Int(Step) is int step) query = WhereStep(query, (ChainStep)step);
            if (Blank(f.Text(Beneficiary)) is string beneficiary)
                query = query.Where(r => r.MainBeneficiary.Contains(beneficiary) || (r.SubBeneficiary != null && r.SubBeneficiary.Contains(beneficiary)));

            var rows = query
                .OrderByDescending(r => r.RequestDate).ThenByDescending(r => r.Id)
                .Select(r => new
                {
                    r.RequestNumber, r.IsVerbal, r.RequestDate, StudyBranch = r.StudyBranch.Name, r.StudyBranch.Track,
                    r.MainBeneficiary, r.SubBeneficiary, r.GovernorateCode, r.CityOrVillage, r.WorkType, r.Urgency,
                    AssignmentNumber = r.Assignment != null ? r.Assignment.AssignmentNumber : null,
                    ProjectCode = r.Project != null ? r.Project.Code : r.Assignment != null ? r.Assignment.ProjectCode : null,
                    Chain = new Chain
                    {
                        RequestId = r.Id,
                        RequestStatus = r.Status,
                        AssignmentStatus = r.Assignment != null ? r.Assignment.Status : null,
                        FollowingDepartment = r.Assignment != null ? r.Assignment.FollowingDepartment.Name : null,
                        ResponseStatus = r.Assignment != null && r.Assignment.Response != null ? r.Assignment.Response.Status : null,
                        Recommendation = r.Assignment != null && r.Assignment.Response != null ? r.Assignment.Response.Recommendation : null,
                        DiwanStage = r.Assignment != null && r.Assignment.Response != null && r.Assignment.Response.DiwanTransaction != null
                            ? r.Assignment.Response.DiwanTransaction.Stage : null,
                        StartOrderStatus = r.Assignment != null && r.Assignment.Response != null && r.Assignment.Response.StartOrder != null
                            ? r.Assignment.Response.StartOrder.Status : null,
                        ProjectStatus = r.Project != null ? r.Project.Status : null,
                        ProjectPhase = r.Project != null ? r.Project.QualityPhase : null
                    }
                });

            ReportColumnDto[] columns =
            [
                Col("رقم الطلب"), Col("تاريخ الطلب", Ct.Date), Col("فرع الدراسة"), Col("المسار", print: false),
                Col("الجهة المستفيدة"), Col("الجهة الفرعية", print: false), Col("المحافظة"), Col("المدينة أو القرية", print: false),
                Col("نوع العمل"), Col("الاستعجال"), Col("رقم التكليف", print: false), Col("كود المشروع"),
                Col("القسم المتابع", print: false), Col("الخطوة الحالية"), Col("عمر الطلب (يوم)", Ct.Number)
            ];
            return QueryAsync(rows, run, columns, x => new object?[]
            {
                x.IsVerbal ? x.RequestNumber + " (شفهي)" : x.RequestNumber, x.RequestDate.Date, x.StudyBranch, StudyRules.Name(x.Track),
                x.MainBeneficiary, x.SubBeneficiary, Governorates.NameOf(x.GovernorateCode), x.CityOrVillage,
                StudyRules.Name(x.WorkType), StudyRules.Name(x.Urgency), x.AssignmentNumber, x.ProjectCode,
                x.Chain.FollowingDepartment, x.Chain.StepText, DaysSince(x.RequestDate)
            }, ct);
        }
    }

    /// <summary>
    /// الدراسات المتوقفة: كل دراسة لم تنتهِ ولم يُسجَّل في سجلها نشاط منذ N يوماً، مع خطوتها ومن يُنتظر منه الإجراء
    /// (صفة الموقّع إن كان المستند ينتظر توقيعاً). حدّ صفحات الدراسات.
    /// </summary>
    public class StalledStudiesReport : ReportBase
    {
        private const string Days = "days";
        private const int DefaultDays = 14;

        public StalledStudiesReport(DataContext db) : base(db) { }

        public override string Key => "study-stalled";
        public override string Title => "الدراسات المتوقفة";
        public override string Group => "فرع الدراسات";
        public override string Description => "الدراسات الجارية التي لم يُسجَّل فيها أي نشاط منذ عدد من الأيام (14 افتراضياً): خطوتها ومن يُنتظر منه الإجراء";
        public override string Permission => "ExportStalledStudiesReport";
        public override bool Landscape => true;

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            if (Limit(viewer) == 0) return [];
            var filters = new List<ReportFilterDto> { Number(Days, "بلا نشاط منذ (يوم)", $"{DefaultDays} إن تُرك فارغاً") };
            filters.AddRange(await BranchFiltersAsync(Db, viewer, ct));
            filters.Add(GovernorateFilter());
            filters.Add(WorkTypeFilter());
            filters.Add(Select(Step, "الخطوة الحالية", Steps.Where(s => s.Step is not (ChainStep.Completed or ChainStep.Cancelled))
                .Select(s => new ReportOptionDto(((int)s.Step).ToString(), s.Name))));
            return filters;
        }

        public override async Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var f = run.Filters;
            var days = f.Int(Days) ?? DefaultDays;
            var requests = Apply(Requests(Db, run.Viewer), f)
                .Where(r => r.Status != StudyDocumentStatus.Cancelled
                    && (r.Project == null || r.Project.Status == StudyProjectStatus.Running || r.Project.Status == StudyProjectStatus.Suspended));
            if (f.Int(Step) is int step) requests = WhereStep(requests, (ChainStep)step);

            var heads = await requests.Select(r => new
            {
                r.Id, r.RequestNumber, r.IsVerbal, r.MainBeneficiary, StudyBranch = r.StudyBranch.Name, r.CreatedAt, r.UpdatedAt,
                ProjectCode = r.Project != null ? r.Project.Code : r.Assignment != null ? r.Assignment.ProjectCode : null
            }).ToListAsync(ct);
            var chains = (await Chains(requests).ToListAsync(ct)).ToDictionary(c => c.RequestId);
            var ids = requests.Select(r => r.Id);
            var lastActivity = await Db.StudyActivityLogs.AsNoTracking().Where(l => ids.Contains(l.RequestId))
                .GroupBy(l => l.RequestId).Select(g => new { g.Key, Last = g.Max(l => l.CreatedAt) })
                .ToDictionaryAsync(x => x.Key, x => x.Last, ct);
            var waiting = CurrentlyWaiting(await Signs(Db, requests).ToListAsync(ct))
                .GroupBy(s => s.RequestId).ToDictionary(g => g.Key, g => g.OrderByDescending(s => s.Owner).First());

            var rows = new List<(int Idle, object?[] Row)>();
            foreach (var r in heads)
            {
                var chain = chains[r.Id];
                if (chain.Ended) continue;
                // آخر نشاط: آخر سطر في سجل الدراسة، وإلا آخر تعديل للطلب (أوقات الدراسات محلية)
                var localLast = lastActivity.TryGetValue(r.Id, out var l) ? l : r.UpdatedAt ?? r.CreatedAt;
                var idle = DaysSince(localLast);
                if (idle < days) continue;
                var awaiting = waiting.TryGetValue(r.Id, out var sign)
                    ? $"توقيع {StudyRules.Name(sign.Role)} على {Name(sign.Owner)}"
                    : chain.NextAction ?? "—";
                rows.Add((idle, [
                    r.IsVerbal ? r.RequestNumber + " (شفهي)" : r.RequestNumber, r.ProjectCode, r.MainBeneficiary, r.StudyBranch,
                    chain.StepText, awaiting, localLast.Date, idle
                ]));
            }

            ReportColumnDto[] columns =
            [
                Col("رقم الطلب"), Col("كود المشروع"), Col("الجهة المستفيدة"), Col("فرع الدراسة"),
                Col("الخطوة الحالية"), Col("بانتظار"), Col("آخر نشاط", Ct.Date), Col("أيام بلا نشاط", Ct.Number)
            ];
            return Slice(columns, rows.OrderByDescending(x => x.Idle).Select(x => x.Row).ToList(), run);
        }
    }
}
