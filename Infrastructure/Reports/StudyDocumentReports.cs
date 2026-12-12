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

    /// <summary>
    /// التكلفة التقديرية من إشعارات الرد: المساحات حسب نوع البناء، والتكلفة المبدئية ومجموع جدول التكلفة بعملة الرد،
    /// ومعادلها بالليرة (الرد بالدولار × سعر الصرف المدخل فيه؛ بلا سعر يبقى فارغاً) — حدّ صفحات الدراسات. المجموع على عمود الليرة فقط.
    /// </summary>
    public class StudyCostsReport : ReportBase
    {
        private const string Status = "status", Recommendation = "recommendation";

        public StudyCostsReport(DataContext db) : base(db) { }

        public override string Key => "study-costs";
        public override string Title => "التكلفة التقديرية للدراسات";
        public override string Group => "فرع الدراسات";
        public override string Description => "إشعارات الرد في فترة: المساحات حسب نوع البناء والتكلفة المبدئية ومجموع جدول التكلفة ومعادله بالليرة والمدة المطلوبة";
        public override string Permission => "ExportStudyCostsReport";
        public override bool Landscape => true;

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            if (Limit(viewer) == 0) return [];
            var filters = Period(YearStart, YearEnd).ToList();
            filters.AddRange(await BranchFiltersAsync(Db, viewer, ct));
            filters.Add(GovernorateFilter());
            filters.Add(WorkTypeFilter());
            filters.Add(Select(Recommendation, "التوصية", Enum.GetValues<StudyRecommendation>().Select(r => new ReportOptionDto(((int)r).ToString(), StudyRules.Name(r)))));
            filters.Add(Select(Status, "حالة الرد", Enum.GetValues<StudyDocumentStatus>().Select(s => new ReportOptionDto(((int)s).ToString(), StudyRules.Name(s))),
                hint: "كل الحالات عدا الملغاة إن تُرك فارغاً"));
            return filters;
        }

        public override Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var f = run.Filters;
            var requestIds = Apply(Requests(Db, run.Viewer), f).Select(r => r.Id);
            var query = Db.StudyAssignmentResponses.AsNoTracking().Where(r => requestIds.Contains(r.Assignment.RequestId));
            if (f.Date(From) is DateTime from) query = query.Where(r => r.ResponseDate >= from);
            if (f.EndOfDay(To) is DateTime to) query = query.Where(r => r.ResponseDate <= to);
            if (f.Int(Recommendation) is int recommendation) query = query.Where(r => (int)r.Recommendation == recommendation);
            query = f.Int(Status) is int status
                ? query.Where(r => (int)r.Status == status)
                : query.Where(r => r.Status != StudyDocumentStatus.Cancelled);

            var rows = query
                .OrderBy(r => r.ResponseDate).ThenBy(r => r.Id)
                .Select(r => new
                {
                    r.ResponseNumber, r.ResponseDate, ProjectCode = r.Assignment.ProjectCode, r.Assignment.Request.MainBeneficiary,
                    r.Assignment.Request.GovernorateCode, r.Assignment.Request.WorkType, Following = r.Assignment.FollowingDepartment.Name,
                    r.Recommendation, r.Status, r.SiteArea,
                    Rehabilitation = r.Buildings.Where(b => b.BuildingType == StudyBuildingType.Rehabilitation).Sum(b => (decimal?)b.BuildingsArea),
                    NewConstruction = r.Buildings.Where(b => b.BuildingType == StudyBuildingType.NewConstruction).Sum(b => (decimal?)b.BuildingsArea),
                    Partial = r.Buildings.Where(b => b.BuildingType == StudyBuildingType.PartialRehabilitation).Sum(b => (decimal?)b.BuildingsArea),
                    r.CostsInUsd, r.UsdToSypRate, r.InitialCost,
                    TableTotal = r.CostItems.Sum(c => (decimal?)(c.Quantity * c.UnitPrice * c.Repetitions)),
                    r.RequiredDays, r.PlanningOfficeDays
                });

            ReportColumnDto[] columns =
            [
                Col("رقم الرد"), Col("تاريخ الرد", Ct.Date), Col("كود المشروع"), Col("الجهة المستفيدة"), Col("المحافظة", print: false),
                Col("نوع العمل", print: false), Col("القسم المتابع", print: false), Col("التوصية"), Col("الحالة", print: false),
                Col("مساحة الموقع م²", Ct.Decimal, sum: true), Col("إعادة تأهيل م²", Ct.Decimal, sum: true),
                Col("إنشاء جديد م²", Ct.Decimal, sum: true), Col("تأهيل جزئي م²", Ct.Decimal, sum: true),
                Col("العملة"), Col("سعر الصرف", Ct.Decimal, print: false), Col("التكلفة المبدئية (بعملة الرد)", Ct.Decimal),
                Col("مجموع جدول التكلفة (بعملة الرد)", Ct.Decimal), Col("مجموع الجدول بالليرة", Ct.Money, sum: true), Col("المدة (يوم)", Ct.Number),
                Col("مدة مكتب التخطيط (يوم)", Ct.Number, print: false)
            ];
            return QueryAsync(rows, run, columns, x =>
            {
                var total = x.TableTotal ?? 0m;
                decimal? syp = !x.CostsInUsd ? total : x.UsdToSypRate is decimal rate ? total * rate : null;
                return
                [
                    x.ResponseNumber, x.ResponseDate.Date, x.ProjectCode, x.MainBeneficiary, Governorates.NameOf(x.GovernorateCode),
                    StudyRules.Name(x.WorkType), x.Following, StudyRules.Name(x.Recommendation), StudyRules.Name(x.Status),
                    x.SiteArea, x.Rehabilitation, x.NewConstruction, x.Partial,
                    x.CostsInUsd ? "دولار" : "ليرة", x.CostsInUsd ? x.UsdToSypRate : null, x.InitialCost, total, syp, x.RequiredDays, x.PlanningOfficeDays
                ];
            }, ct);
        }
    }
}
