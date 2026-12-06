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
    /// فلاتر ما قبل المشروع المشتركة: قسم الحد (القسم المتابع) والحالة. الحد كله = حد صفحات الدراسات (فرعه، والمؤسسة لنظرة المؤسسة).
    /// </summary>
    internal static class StudyDocumentFilters
    {
        public const string Department = "department", Status = "status";

        public static async Task<ReportFilterDto> DepartmentAsync(DataContext db, Viewer viewer, string label, CancellationToken ct)
        {
            var limit = Limit(viewer);
            var departments = await db.Departments.AsNoTracking().Where(d => limit == null || d.BranchId == limit).OrderBy(d => d.Name)
                .Select(d => new ReportOptionDto(d.Id.ToString(), limit == null ? d.Name + " — " + d.Branch.Name : d.Name, limit == null ? d.BranchId.ToString() : null))
                .ToListAsync(ct);
            return Select(Department, label, departments, dependsOn: limit == null ? "branch" : null);
        }

        public static ReportFilterDto DocumentStatus(string label = "حالة الرد", string hint = "كل الحالات عدا الملغاة إن تُرك فارغاً") =>
            Select(Status, label, Enum.GetValues<StudyDocumentStatus>().Select(s => new ReportOptionDto(((int)s).ToString(), StudyRules.Name(s))), hint: hint);

        /// <summary>الردود ضمن الحد والفلاتر المشتركة (الفرع، فرع الدراسة، المحافظة، نوع العمل، الفترة على تاريخ الرد، الحالة)</summary>
        public static IQueryable<StudyAssignmentResponse> Responses(DataContext db, ReportRun run)
        {
            var f = run.Filters;
            var requestIds = Apply(Requests(db, run.Viewer), f).Select(r => r.Id);
            var query = db.StudyAssignmentResponses.AsNoTracking().Where(r => requestIds.Contains(r.Assignment.RequestId));
            if (f.Date(From) is DateTime from) query = query.Where(r => r.ResponseDate >= from);
            if (f.EndOfDay(To) is DateTime to) query = query.Where(r => r.ResponseDate <= to);
            if (f.Int(Department) is int department) query = query.Where(r => r.Assignment.FollowingDepartmentId == department);
            return f.Int(Status) is int status
                ? query.Where(r => (int)r.Status == status)
                : query.Where(r => r.Status != StudyDocumentStatus.Cancelled);
        }

        public static async Task<List<ReportFilterDto>> ResponseFiltersAsync(DataContext db, Viewer viewer, CancellationToken ct)
        {
            var filters = Period(YearStart, YearEnd).ToList();
            filters.AddRange(await BranchFiltersAsync(db, viewer, ct));
            filters.Add(GovernorateFilter());
            filters.Add(WorkTypeFilter());
            filters.Add(await DepartmentAsync(db, viewer, "القسم المتابع", ct));
            filters.Add(DocumentStatus());
            return filters;
        }
    }

    /// <summary>التكليفات ومواعيد الرد عليها: الموعد النهائي، وتاريخ إشعار الرد، والتأخر عنه بالأيام (المتأخر بلا رد يُحسب إلى اليوم)</summary>
    public class StudyAssignmentDeadlinesReport : ReportBase
    {
        private const string Priority = "priority", Late = "late";

        public StudyAssignmentDeadlinesReport(DataContext db) : base(db) { }

        public override string Key => "study-assignment-deadlines";
        public override string Title => "التكليفات ومواعيد الرد";
        public override string Group => "فرع الدراسات";
        public override string Description => "التكليفات (IPA) بموعد الرد النهائي لكل منها، وتاريخ إشعار الرد، والتأخر عن الموعد بالأيام حسب القسم المتابع";
        public override string Permission => "ExportStudyAssignmentDeadlinesReport";
        public override bool Landscape => true;

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            if (Limit(viewer) == 0) return [];
            var filters = Period(YearStart, YearEnd).ToList();
            filters.AddRange(await BranchFiltersAsync(Db, viewer, ct));
            filters.Add(await StudyDocumentFilters.DepartmentAsync(Db, viewer, "القسم المتابع", ct));
            filters.Add(Select(Priority, "الأولوية", Enum.GetValues<StudyPriority>().Select(p => new ReportOptionDto(((int)p).ToString(), StudyRules.Name(p)))));
            filters.Add(StudyDocumentFilters.DocumentStatus("حالة التكليف"));
            filters.Add(Select(Late, "المتأخرة فقط", YesOnly("تجاوزت موعد الرد")));
            return filters;
        }

        public override async Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var f = run.Filters;
            var requestIds = Apply(Requests(Db, run.Viewer), f).Select(r => r.Id);
            var query = Db.StudyAssignments.AsNoTracking().Where(a => requestIds.Contains(a.RequestId));
            if (f.Date(From) is DateTime from) query = query.Where(a => a.ReferralDate >= from);
            if (f.EndOfDay(To) is DateTime to) query = query.Where(a => a.ReferralDate <= to);
            if (f.Int(StudyDocumentFilters.Department) is int department) query = query.Where(a => a.FollowingDepartmentId == department);
            if (f.Int(Priority) is int priority) query = query.Where(a => (int)a.Priority == priority);
            query = f.Int(StudyDocumentFilters.Status) is int status
                ? query.Where(a => (int)a.Status == status)
                : query.Where(a => a.Status != StudyDocumentStatus.Cancelled);

            var items = await query
                .OrderBy(a => a.ResponseDeadline)
                .Select(a => new
                {
                    a.AssignmentNumber, a.ReferralDate, a.ResponseDeadline, a.Priority, Department = a.FollowingDepartment.Name,
                    a.ProjectCode, a.Request.MainBeneficiary, a.Status,
                    ResponseNumber = a.Response != null ? a.Response.ResponseNumber : null,
                    ResponseDate = a.Response != null && a.Response.Status != StudyDocumentStatus.Cancelled ? (DateTime?)a.Response.ResponseDate : null,
                    ResponseStatus = a.Response != null ? (StudyDocumentStatus?)a.Response.Status : null
                }).ToListAsync(ct);

            var today = DateTime.Today;
            var lateOnly = f.Int(Late) == 1;
            var rows = new List<object?[]>();
            foreach (var a in items)
            {
                // بلا رد: التأخر إلى اليوم ما دام التكليف معتمداً (المسودة والمعلّق لم يصلا إلى القسم المتابع بعد)
                var answered = a.ResponseDate?.Date;
                var reference = answered ?? (a.Status == StudyDocumentStatus.Approved ? today : (DateTime?)null);
                int? delay = reference is DateTime d ? (d - a.ResponseDeadline.Date).Days : null;
                if (lateOnly && delay is not > 0) continue;
                rows.Add([
                    a.AssignmentNumber, a.ReferralDate.Date, a.ResponseDeadline.Date, StudyRules.Name(a.Priority), a.Department, a.ProjectCode,
                    a.MainBeneficiary, StudyRules.Name(a.Status), a.ResponseNumber, answered,
                    a.ResponseStatus is StudyDocumentStatus s ? StudyRules.Name(s) : "لم يُكتب",
                    answered is DateTime r ? (r - a.ReferralDate.Date).Days : null, delay is int late ? Math.Max(0, late) : null
                ]);
            }

            ReportColumnDto[] columns =
            [
                Col("رقم التكليف"), Col("تاريخ الإحالة", Ct.Date), Col("موعد الرد", Ct.Date), Col("الأولوية"), Col("القسم المتابع"),
                Col("كود المشروع", print: false), Col("الجهة المستفيدة", print: false), Col("حالة التكليف", print: false),
                Col("رقم الرد"), Col("تاريخ الرد", Ct.Date), Col("حالة الرد"), Col("مدة الرد (يوم)", Ct.Number), Col("التأخر (يوم)", Ct.Number)
            ];
            return Slice(columns, rows, run);
        }
    }

    /// <summary>
    /// مباني إشعارات الرد: سطر لكل مبنى بنوعه ورمزه ووظيفته ومساحته وتكراره، وسعر المتر وكلفته من بند التكلفة المقابل له
    /// (بند واحد لكل مبنى بالترتيب: النوع ثم ترتيب السطر — StudyResponseBuildings)، بعملة الرد ومعادلها بالليرة.
    /// </summary>
    public class StudyBuildingsReport : ReportBase
    {
        private const string BuildingType = "buildingType", Function = "function";

        public StudyBuildingsReport(DataContext db) : base(db) { }

        public override string Key => "study-buildings";
        public override string Title => "مباني الدراسات وكلفة المتر";
        public override string Group => "فرع الدراسات";
        public override string Description => "كل مبنى في إشعارات الرد: نوعه ووظيفته ومساحته وتكراره وسعر المتر المربع وكلفته";
        public override string Permission => "ExportStudyBuildingsReport";
        public override bool Landscape => true;

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            if (Limit(viewer) == 0) return [];
            var filters = await StudyDocumentFilters.ResponseFiltersAsync(Db, viewer, ct);
            filters.Add(Select(BuildingType, "نوع البناء", Enum.GetValues<StudyBuildingType>().Select(b => new ReportOptionDto(((int)b).ToString(), StudyRules.Name(b)))));
            filters.Add(Text(Function, "الوظيفة", "جزء من الوظيفة، مثل «مدرسة»"));
            return filters;
        }

        public override async Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var f = run.Filters;
            var responses = StudyDocumentFilters.Responses(Db, run);
            var heads = await responses.Select(r => new
            {
                r.Id, r.ResponseNumber, r.ResponseDate, r.Assignment.ProjectCode, r.Assignment.Request.MainBeneficiary,
                r.Assignment.Request.GovernorateCode, r.CostsInUsd, r.UsdToSypRate
            }).ToDictionaryAsync(r => r.Id, ct);
            var ids = responses.Select(r => r.Id);
            var details = (await Db.Set<ResponseBuildingDetail>().AsNoTracking().Where(d => ids.Contains(d.ResponseId))
                    .Select(d => new { d.ResponseId, d.BuildingType, d.SortOrder, d.Code, d.Function, d.Area, d.Repetitions, d.Note }).ToListAsync(ct))
                .ToLookup(d => d.ResponseId);
            var costs = (await Db.ResponseCostItems.AsNoTracking().Where(c => ids.Contains(c.ResponseId))
                    .Select(c => new { c.ResponseId, c.SortOrder, c.UnitPrice, c.Quantity, c.Repetitions }).ToListAsync(ct))
                .ToLookup(c => c.ResponseId);

            int? type = f.Int(BuildingType);
            var function = Blank(f.Text(Function));
            var rows = new List<object?[]>();
            foreach (var head in heads.Values.OrderBy(h => h.ResponseDate).ThenBy(h => h.Id))
            {
                var ordered = details[head.Id].OrderBy(d => d.BuildingType).ThenBy(d => d.SortOrder).ToList();
                var items = costs[head.Id].OrderBy(c => c.SortOrder).ToList();
                for (var i = 0; i < ordered.Count; i++)
                {
                    var d = ordered[i];
                    if (type != null && (int)d.BuildingType != type) continue;
                    if (function != null && !d.Function.Contains(function, StringComparison.OrdinalIgnoreCase)) continue;
                    var item = i < items.Count ? items[i] : null;
                    decimal? cost = item == null ? null : item.Quantity * item.UnitPrice * item.Repetitions;
                    decimal? syp = cost == null ? null : !head.CostsInUsd ? cost : head.UsdToSypRate is decimal rate ? cost * rate : null;
                    rows.Add([
                        head.ResponseNumber, head.ResponseDate.Date, head.ProjectCode, head.MainBeneficiary, Governorates.NameOf(head.GovernorateCode),
                        StudyRules.Name(d.BuildingType), d.Code, d.Function, d.Area, d.Repetitions, d.Area * d.Repetitions,
                        head.CostsInUsd ? "دولار" : "ليرة", item?.UnitPrice, cost, syp, d.Note
                    ]);
                }
            }

            ReportColumnDto[] columns =
            [
                Col("رقم الرد"), Col("تاريخ الرد", Ct.Date, print: false), Col("كود المشروع"), Col("الجهة المستفيدة"), Col("المحافظة", print: false),
                Col("نوع البناء"), Col("الرمز"), Col("الوظيفة"), Col("مساحة المبنى م²", Ct.Decimal), Col("التكرار", Ct.Number, sum: true),
                Col("المساحة الكاملة م²", Ct.Decimal, sum: true), Col("العملة"), Col("سعر المتر", Ct.Decimal),
                Col("الكلفة (بعملة الرد)", Ct.Decimal), Col("الكلفة بالليرة", Ct.Money, sum: true), Col("ملاحظة", print: false)
            ];
            return Slice(columns, rows, run);
        }
    }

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
                    r.Recommendation, Department = r.Assignment.FollowingDepartment.Name, r.Assignment.Request.MainBeneficiary,
                    r.Assignment.Request.GovernorateCode, r.Assignment.Request.WorkType, StudyBranch = r.Assignment.Request.StudyBranch.Name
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
                t.Id, t.TransactionNumber, t.Response.ResponseNumber, t.Response.Assignment.ProjectCode, t.Response.Assignment.Request.MainBeneficiary,
                t.Stage, t.DispatchNumber, t.DispatchDate, t.ReplyNumber, t.ReplyDate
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
                    done.FirstOrDefault()?.DispatchDate.Date ?? t.DispatchDate.Date, t.DispatchNumber, t.ReplyNumber, t.ReplyDate?.Date,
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
