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
                p.Id, p.RequestId, p.Code, p.Name, p.Request.StudyBranch.Track, p.Status, p.QualityPhase, p.QualityApprovedAt, p.QualityReturnReason,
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

    /// <summary>
    /// المشاريع المسلّمة ومدة دورة الدراسة: تواريخ الطلب وإنشاء المشروع واعتماد الجودة ومخطط التنفيذ والطباعة والأرشفة والتسليم،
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
                p.Id, p.Code, p.Name, StudyBranch = p.Request.StudyBranch.Name, p.Request.MainBeneficiary, p.Request.RequestDate, p.CreatedAt,
                p.QualityApprovedAt, p.ScheduleSubmittedAt, p.ArchivedAt, p.ActualEndDate, p.PlannedEndDate,
                HandedOverBy = p.HandedOverBy != null ? p.HandedOverBy.FullName : null, p.HandedOverAt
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
                Col("مخطط التنفيذ", Ct.Date, print: false), Col("الطباعة والأرشفة", Ct.Date, print: false), Col("التسليم", Ct.Date),
                Col("قبل المشروع (يوم)", Ct.Number), Col("التنفيذ (يوم)", Ct.Number), Col("المدة الكلية (يوم)", Ct.Number),
                Col("عن النهاية المخططة (يوم)", Ct.Number), Col("مؤكّد التسليم", print: false)
            ];
            return Slice(columns, rows, run);
        }
    }

    /// <summary>
    /// حِمل مهام المراحل: المهام المسندة إلى كل قسم أو مكتب أو موظف، بحالاتها والمتأخر منها ومتوسط إنجازها، في مشاريع الحد.
    /// الحد: مشاريع الفرع لمن يرى المشروع كاملاً، والمشاريع التي يديرها، ومهام قسمه لمن يملك ViewDepartmentStudyTasks.
    /// القسم: المهمة المسندة إلى مكتب تُنسب إلى قسم المكتب، والمسندة إلى موظف إلى قسمه الحالي.
    /// </summary>
    public class StudyTaskLoadReport : ReportBase
    {
        private const string By = "by", ProjectStatus = "projectStatus";

        public StudyTaskLoadReport(DataContext db) : base(db) { }

        public override string Key => "study-task-load";
        public override string Title => "حِمل مهام المشاريع";
        public override string Group => "فرع الدراسات";
        public override string Description => "مهام مراحل المشاريع لكل قسم أو مكتب أو موظف: عددها وحالاتها والمتأخر منها ومتوسط إنجازها وعدد المشاريع";
        public override string Permission => "ExportStudyTaskLoadReport";

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            if (Limit(viewer) == 0) return [];
            var filters = new List<ReportFilterDto>
            {
                Select(By, "التجميع حسب", [new("1", "القسم"), new("2", "المكتب"), new("3", "الموظف")], @default: "1", hint: "القسم إن تُرك فارغاً")
            };
            filters.AddRange(await BranchFiltersAsync(Db, viewer, ct));
            filters.Add(Select(ProjectStatus, "حالة المشروع", Enum.GetValues<StudyProjectStatus>().Select(s => new ReportOptionDto(((int)s).ToString(), StudyRules.Name(s))),
                hint: "الجارية إن تُرك فارغاً"));
            return filters;
        }

        public override async Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var f = run.Filters;
            var viewer = run.Viewer;
            var limit = Limit(viewer);
            var all = StudyProjectScope.SeesAll(viewer);
            var me = viewer.Id;
            int? myDepartment = viewer.Has(StudyPermissions.ViewDepartmentTasks) ? viewer.User.DepartmentId : null;
            var status = (StudyProjectStatus)(f.Int(ProjectStatus) ?? (int)StudyProjectStatus.Running);

            var projectIds = StudyProjectScope.Filter(Db.StudyProjects.AsNoTracking().Where(p => (limit == null || p.BranchId == limit) && p.Status == status), f)
                .Select(p => p.Id);
            var tasks = await Db.StageTasks.AsNoTracking()
                .Where(t => projectIds.Contains(t.Stage.ProjectId))
                .Select(t => new
                {
                    t.Stage.ProjectId, ManagerId = t.Stage.Project.ManagerUserId, t.TargetType, t.Status, t.Progress, t.PlannedEndDate,
                    DepartmentId = t.TargetType == StudyTaskTarget.Department ? t.DepartmentId
                        : t.TargetType == StudyTaskTarget.Office ? (int?)t.Office!.DepartmentId : t.Assignee!.DepartmentId,
                    Department = t.TargetType == StudyTaskTarget.Department ? t.Department!.Name
                        : t.TargetType == StudyTaskTarget.Office ? t.Office!.Department.Name
                        : t.Assignee!.Department != null ? t.Assignee.Department.Name : null,
                    Office = t.TargetType == StudyTaskTarget.Office ? t.Office!.Name
                        : t.TargetType == StudyTaskTarget.User && t.Assignee!.Office != null ? t.Assignee.Office.Name : null,
                    User = t.TargetType == StudyTaskTarget.User ? t.Assignee!.FullName : null
                }).ToListAsync(ct);
            tasks = tasks.Where(t => all || t.ManagerId == me || (myDepartment != null && t.DepartmentId == myDepartment)).ToList();

            var by = f.Int(By) ?? 1;
            if (by == 3) tasks = tasks.Where(t => t.User != null).ToList();
            var today = DateTime.Today;
            var rows = tasks
                .GroupBy(t => by switch
                {
                    2 => (Name: t.Office ?? "— على القسم مباشرة —", Department: t.Department ?? "—"),
                    3 => (Name: t.User!, Department: t.Department ?? "—"),
                    _ => (Name: t.Department ?? "— بلا قسم —", Department: "")
                })
                .OrderByDescending(g => g.Count())
                .Select(g => (by == 1 ? new object?[] { g.Key.Name } : [g.Key.Name, g.Key.Department]).Concat(new object?[]
                {
                    g.Count(), g.Count(t => t.Status == StudyTaskStatus.NotStarted),
                    g.Count(t => t.Status == StudyTaskStatus.InProgress), g.Count(t => t.Status == StudyTaskStatus.Done),
                    g.Count(t => t.Status != StudyTaskStatus.Done && t.PlannedEndDate != null && t.PlannedEndDate.Value.Date < today),
                    Math.Round(g.Average(t => t.Progress), 1), g.Select(t => t.ProjectId).Distinct().Count()
                }).ToArray()).ToList();

            List<ReportColumnDto> columns = [Col(by switch { 2 => "المكتب", 3 => "الموظف", _ => "القسم" })];
            if (by != 1) columns.Add(Col("القسم"));
            columns.AddRange(
            [
                Col("المهام", Ct.Number, sum: true), Col("لم تبدأ", Ct.Number, sum: true), Col("جارية", Ct.Number, sum: true),
                Col("منجزة", Ct.Number, sum: true), Col("متأخرة", Ct.Number, sum: true), Col("متوسط الإنجاز %", Ct.Decimal), Col("المشاريع", Ct.Number)
            ]);
            return Slice(columns, rows, run);
        }
    }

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
                d.Id, d.Project.Code, Project = d.Project.Name, d.Project.Request.StudyBranch.Track, d.Kind, d.Name, d.DrawingNumber, d.DrawingDate,
                Department = d.Department.Name, d.Status, PreparedBy = d.PreparedBy.FullName,
                BasedOn = d.BasedOnVersion != null ? (int?)d.BasedOnVersion.VersionNumber : null
            }).ToListAsync(ct);
            var ids = query.Select(d => d.Id);
            var versions = (await Db.ArchitecturalVersions.AsNoTracking().Where(v => ids.Contains(v.DrawingId))
                    .Select(v => new
                    {
                        v.DrawingId, v.VersionNumber, v.Status,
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
