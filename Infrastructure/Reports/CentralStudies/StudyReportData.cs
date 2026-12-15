using Application.Common;
using Application.DTOs.Response.Reports;
using Application.Features.CentralStudies;
using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using static Application.Features.Reports.ReportFilters;

namespace Infrastructure.Reports.CentralStudies
{
    /// <summary>
    /// ما تشترك فيه تقارير فرع الدراسات (2026-12-06): حدّ الفرع (StudyRules.BranchLimit = حدّ صفحات الدراسات)، فلاتر فرع الدراسة
    /// والمحافظة ونوع العمل، والخطوة الحالية لكل دراسة في السلسلة (الطلب ← التكليف ← الرد ← الديوان ← أمر البدء ← المشروع).
    /// </summary>
    internal static class StudyReportData
    {
        public const string StudyBranchKey = "studyBranch", Governorate = "governorate", WorkType = "workType", Step = "step";

        /// <summary>حدّ الفرع: null = المؤسسة كلها، 0 = لا فرع → لا شيء</summary>
        public static int? Limit(Viewer viewer) => StudyRules.BranchLimit(viewer);

        public static IQueryable<StudyRequest> Requests(DataContext db, Viewer viewer)
        {
            var limit = Limit(viewer);
            return db.StudyRequests.AsNoTracking().Where(r => limit == null || r.BranchId == limit);
        }

        /// <summary>فلتر فرع النظام (لنظرة المؤسسة فقط) ثم فرع الدراسة (المركزية أو الجغرافي) ضمن الحد</summary>
        public static async Task<List<ReportFilterDto>> BranchFiltersAsync(DataContext db, Viewer viewer, CancellationToken ct)
        {
            var limit = Limit(viewer);
            var filters = new List<ReportFilterDto>();
            if (limit == null)
            {
                var branches = await db.Branches.AsNoTracking().OrderBy(b => b.Name)
                    .Select(b => new ReportOptionDto(b.Id.ToString(), b.Name, null)).ToListAsync(ct);
                filters.Add(Select("branch", "الفرع", branches));
            }
            var studyBranches = await db.StudyBranches.AsNoTracking()
                .Where(b => limit == null || b.BranchId == limit)
                .OrderBy(b => b.BranchId).ThenBy(b => b.Code)
                .Select(b => new ReportOptionDto(b.Id.ToString(), limit == null ? b.Name + " — " + b.Branch.Name : b.Name,
                    limit == null ? b.BranchId.ToString() : null))
                .ToListAsync(ct);
            filters.Add(Select(StudyBranchKey, "فرع الدراسة", studyBranches, dependsOn: limit == null ? "branch" : null));
            return filters;
        }

        public static ReportFilterDto GovernorateFilter() =>
            Select(Governorate, "المحافظة", Governorates.All.Select(g => new ReportOptionDto(g.Code, g.NameAr)));

        public static ReportFilterDto WorkTypeFilter() =>
            Select(WorkType, "نوع العمل", Enum.GetValues<StudyWorkType>().Select(w => new ReportOptionDto(((int)w).ToString(), StudyRules.Name(w))));

        /// <summary>فلاتر الطلب المشتركة (الفرع، فرع الدراسة، المحافظة، نوع العمل) على أي استعلام يصل إلى الطلب</summary>
        public static IQueryable<StudyRequest> Apply(IQueryable<StudyRequest> query, Application.Interfaces.Reports.ReportFilterValues f)
        {
            if (f.Int("branch") is int branch) query = query.Where(r => r.BranchId == branch);
            if (f.Int(StudyBranchKey) is int studyBranch) query = query.Where(r => r.StudyBranchId == studyBranch);
            if (f.Text(Governorate) is string governorate) query = query.Where(r => r.GovernorateCode == governorate);
            if (f.Int(WorkType) is int workType) query = query.Where(r => (int)r.WorkType == workType);
            return query;
        }

        // ════════════════════ الخطوة الحالية في السلسلة ════════════════════

        /// <summary>أعمق مستند موجود في السلسلة (الطلب الملغى والمشروع المنتهي حالتان مستقلتان)</summary>
        public enum ChainStep { Request = 1, Assignment = 2, Response = 3, Diwan = 4, StartOrder = 5, Project = 6, Completed = 7, Cancelled = 8 }

        public static readonly (ChainStep Step, string Name)[] Steps =
        [
            (ChainStep.Request, "الطلب"), (ChainStep.Assignment, "التكليف"), (ChainStep.Response, "إشعار الرد"),
            (ChainStep.Diwan, "الديوان"), (ChainStep.StartOrder, "أمر البدء"), (ChainStep.Project, "المشروع (قيد العمل)"),
            (ChainStep.Completed, "مشروع مكتمل"), (ChainStep.Cancelled, "ملغى")
        ];

        public static ReportFilterDto StepFilter() =>
            Select(Step, "الخطوة الحالية", Steps.Select(s => new ReportOptionDto(((int)s.Step).ToString(), s.Name)));

        /// <summary>شرط الخطوة في SQL (يطابق Chain.Step)</summary>
        public static IQueryable<StudyRequest> WhereStep(IQueryable<StudyRequest> q, ChainStep step) => step switch
        {
            ChainStep.Cancelled => q.Where(r => r.Status == StudyDocumentStatus.Cancelled
                || (r.Project != null && r.Project.Status == StudyProjectStatus.Cancelled)),
            ChainStep.Completed => q.Where(r => r.Status != StudyDocumentStatus.Cancelled && r.Project != null && r.Project.Status == StudyProjectStatus.Completed),
            ChainStep.Project => q.Where(r => r.Status != StudyDocumentStatus.Cancelled && r.Project != null
                && (r.Project.Status == StudyProjectStatus.Running || r.Project.Status == StudyProjectStatus.Suspended)),
            ChainStep.StartOrder => q.Where(r => r.Status != StudyDocumentStatus.Cancelled && r.Project == null
                && r.Assignment!.Response!.StartOrder != null),
            ChainStep.Diwan => q.Where(r => r.Status != StudyDocumentStatus.Cancelled && r.Project == null
                && r.Assignment!.Response!.StartOrder == null && r.Assignment.Response.DiwanTransaction != null),
            ChainStep.Response => q.Where(r => r.Status != StudyDocumentStatus.Cancelled && r.Project == null
                && r.Assignment!.Response != null && r.Assignment.Response.StartOrder == null && r.Assignment.Response.DiwanTransaction == null),
            ChainStep.Assignment => q.Where(r => r.Status != StudyDocumentStatus.Cancelled && r.Project == null
                && r.Assignment != null && r.Assignment.Response == null),
            _ => q.Where(r => r.Status != StudyDocumentStatus.Cancelled && r.Project == null && r.Assignment == null)
        };

        /// <summary>حالة سلسلة دراسة واحدة كما تُقرأ من القاعدة (حقول قليلة بلا Include)</summary>
        public sealed class Chain
        {
            public int RequestId { get; init; }
            public StudyDocumentStatus RequestStatus { get; init; }
            public StudyDocumentStatus? AssignmentStatus { get; init; }
            public string? FollowingDepartment { get; init; }
            public StudyDocumentStatus? ResponseStatus { get; init; }
            public StudyRecommendation? Recommendation { get; init; }
            public StudyDiwanStage? DiwanStage { get; init; }
            public StudyDocumentStatus? StartOrderStatus { get; init; }
            public StudyProjectStatus? ProjectStatus { get; init; }
            public StudyQualityPhase? ProjectPhase { get; init; }
            /// <summary>اكتملت تواقيع الجدول الزمني لتنفيذ المشروع (الخطوة 4)</summary>
            public bool ScheduleApproved { get; init; }
            /// <summary>اعتمده ضبط الجودة (في الخطوة 2 = بانتظار توقيع رئيس الفرع، 2026-12-12)</summary>
            public bool QualityApproved { get; init; }

            public ChainStep Step =>
                RequestStatus == StudyDocumentStatus.Cancelled || ProjectStatus == StudyProjectStatus.Cancelled ? ChainStep.Cancelled
                : ProjectStatus == StudyProjectStatus.Completed ? ChainStep.Completed
                : ProjectStatus != null ? ChainStep.Project
                : StartOrderStatus != null ? ChainStep.StartOrder
                : DiwanStage != null ? ChainStep.Diwan
                : ResponseStatus != null ? ChainStep.Response
                : AssignmentStatus != null ? ChainStep.Assignment
                : ChainStep.Request;

            /// <summary>السلسلة انتهت: مشروع مكتمل أو ملغى، أو رد معتمد بتوصية «غير متاح»</summary>
            public bool Ended => Step is ChainStep.Completed or ChainStep.Cancelled
                || (Step == ChainStep.Response && ResponseStatus == StudyDocumentStatus.Approved && Recommendation == StudyRecommendation.NotAvailable);

            /// <summary>الخطوة بحالة مستندها، مثل «إشعار الرد — بانتظار الاعتماد»</summary>
            public string StepText => Step switch
            {
                ChainStep.Cancelled => RequestStatus == StudyDocumentStatus.Cancelled ? "الطلب ملغى" : "المشروع ملغى",
                ChainStep.Completed => "مشروع مكتمل (سُلِّم)",
                ChainStep.Project => ProjectStatus == StudyProjectStatus.Suspended ? "المشروع — متوقف"
                    : "المشروع — " + StudyRules.Name(ProjectPhase ?? StudyQualityPhase.Execution, ScheduleApproved, QualityApproved),
                ChainStep.StartOrder => "أمر البدء — " + StudyRules.Name(StartOrderStatus!.Value),
                ChainStep.Diwan => "الديوان — " + StudyRules.Name(DiwanStage!.Value),
                ChainStep.Response => Recommendation == StudyRecommendation.NotAvailable && ResponseStatus == StudyDocumentStatus.Approved
                    ? "إشعار الرد — معتمد بتوصية «غير متاح»" : "إشعار الرد — " + StudyRules.Name(ResponseStatus!.Value),
                ChainStep.Assignment => "التكليف — " + StudyRules.Name(AssignmentStatus!.Value),
                _ => "الطلب — " + StudyRules.Name(RequestStatus)
            };

            /// <summary>من يُنتظر منه الإجراء التالي حين لا يكون توقيعاً معلّقاً (التوقيع المعلّق يُقرأ من سطور التواقيع)</summary>
            public string? NextAction => Step switch
            {
                ChainStep.Request => RequestStatus == StudyDocumentStatus.Approved ? "إصدار التكليف (التخطيط وإدارة المشاريع)" : "إرسال الطلب (منشئه)",
                ChainStep.Assignment => AssignmentStatus switch
                {
                    StudyDocumentStatus.Approved => "إشعار الرد: " + (FollowingDepartment ?? "القسم المتابع"),
                    StudyDocumentStatus.Cancelled => "التكليف ملغى",
                    StudyDocumentStatus.PendingApproval => null,
                    _ => "إرسال التكليف للاعتماد"
                },
                ChainStep.Response => ResponseStatus switch
                {
                    StudyDocumentStatus.Approved => Recommendation == StudyRecommendation.NotAvailable ? null : "الديوان: تسجيل المعاملة",
                    StudyDocumentStatus.Cancelled => "إشعار الرد ملغى",
                    StudyDocumentStatus.PendingApproval => null,
                    _ => "إكمال الرد وإرساله: " + (FollowingDepartment ?? "القسم المتابع")
                },
                ChainStep.Diwan => DiwanStage switch
                {
                    StudyDiwanStage.Registering or StudyDiwanStage.ReturnedToDiwan or StudyDiwanStage.ReadyToResend => "الديوان",
                    StudyDiwanStage.AtBranchHead => "رئيس الفرع: إحالة المعاملة",
                    StudyDiwanStage.CentralApproved => "إصدار أمر البدء",
                    StudyDiwanStage.CentralRejected => "مدير المشاريع: اختيار التعديل",
                    StudyDiwanStage.PlanningRevision => "التخطيط: تعديل الرد وتوقيعه",
                    StudyDiwanStage.TechnicalRevision => "القسم المتابع: تعديل الرد",
                    _ => "المعاملة ملغاة"
                },
                ChainStep.StartOrder => StartOrderStatus switch
                {
                    StudyDocumentStatus.Approved => "إنشاء المشروع",
                    StudyDocumentStatus.Cancelled => "أمر البدء ملغى",
                    StudyDocumentStatus.PendingApproval => null,
                    _ => "إرسال أمر البدء للاعتماد"
                },
                ChainStep.Project => ProjectStatus == StudyProjectStatus.Suspended ? "إعادة تفعيل المشروع" : ProjectPhase switch
                {
                    StudyQualityPhase.QualityControl => QualityApproved ? "رئيس الفرع: توقيع اعتماد ضبط الجودة" : "ضبط الجودة",
                    StudyQualityPhase.QualityApproved => "التخطيط: رفع الجدول الزمني لتنفيذ المشروع",
                    StudyQualityPhase.ScheduleUploaded => ScheduleApproved ? "مكتب الطباعة والأرشفة" : "تواقيع الجدول الزمني لتنفيذ المشروع",
                    StudyQualityPhase.Archived => "تأكيد التسليم (الديوان أو التنسيق والارتباط)",
                    _ => "الأقسام: مراحل العمل ثم الإحالة إلى الجودة"
                },
                _ => null
            };
        }

        public static IQueryable<Chain> Chains(IQueryable<StudyRequest> requests) => requests.Select(r => new Chain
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
            ProjectPhase = r.Project != null ? r.Project.QualityPhase : null,
            ScheduleApproved = r.Project != null && r.Project.ScheduleApprovedAt != null,
            QualityApproved = r.Project != null && r.Project.QualityApprovedAt != null
        });

        // ════════════════════ سطور التواقيع ════════════════════

        /// <summary>مالك سطر التوقيع (المستند الموقَّع)</summary>
        public enum SignOwner { Assignment = 1, Response = 2, Diwan = 3, StartOrder = 4, DesignApproval = 5, Project = 6, Schedule = 7, Quality = 8 }

        public static string Name(SignOwner owner) => owner switch
        {
            SignOwner.Assignment => "التكليف (IPA)",
            SignOwner.Response => "إشعار الرد",
            SignOwner.Diwan => "معاملة الديوان",
            SignOwner.StartOrder => "أمر البدء (PIO)",
            SignOwner.DesignApproval => "اعتماد المخططات (CDA)",
            SignOwner.Schedule => "الجدول الزمني لتنفيذ المشروع",
            SignOwner.Quality => "اعتماد ضبط الجودة",
            _ => "تسليم المشروع"
        };

        public static StudyEntityType EntityOf(SignOwner owner) => owner switch
        {
            SignOwner.Assignment => StudyEntityType.Assignment,
            SignOwner.Response => StudyEntityType.Response,
            SignOwner.Diwan => StudyEntityType.DiwanTransaction,
            SignOwner.StartOrder => StudyEntityType.StartOrder,
            SignOwner.DesignApproval => StudyEntityType.DesignApproval,
            SignOwner.Schedule => StudyEntityType.ExecutionSchedule,
            SignOwner.Quality => StudyEntityType.QualityApproval,
            _ => StudyEntityType.Project
        };

        /// <summary>سطر توقيع بمستنده وطلبه، وهل مستنده ينتظر التواقيع الآن (سطور المستند المرفوض أو الملغى لا تُعدّ معلّقة)</summary>
        public sealed class Sign
        {
            public SignOwner Owner { get; init; }
            public int OwnerId { get; init; }
            public int RequestId { get; init; }
            public StudySignerRole Role { get; init; }
            public int SortOrder { get; init; }
            public StudyDecision Decision { get; init; }
            public DateTime? DecidedAt { get; init; }
            public bool OwnerWaiting { get; init; }
            /// <summary>بداية انتظار السطر الأول: للتسليم تأكيد الطباعة والأرشفة، وللجدول الزمني لتنفيذ المشروع تأكيد رفعه</summary>
            public DateTime? SentAt { get; init; }
        }

        /// <summary>سطور التواقيع لطلبات الحد (يُترجم إلى SQL واحد بانضمامات يسارية)</summary>
        public static IQueryable<Sign> Signs(DataContext db, IQueryable<StudyRequest> requests)
        {
            var ids = requests.Select(r => r.Id);
            return db.StudyApprovals.AsNoTracking()
                .Select(a => new Sign
                {
                    Owner = a.AssignmentId != null ? SignOwner.Assignment
                        : a.ResponseId != null ? SignOwner.Response
                        : a.DiwanTransactionId != null ? SignOwner.Diwan
                        : a.StartOrderId != null ? SignOwner.StartOrder
                        : a.DesignApprovalId != null ? SignOwner.DesignApproval
                        : a.ScheduleProjectId != null ? SignOwner.Schedule
                        : a.QualityProjectId != null ? SignOwner.Quality
                        : SignOwner.Project,
                    OwnerId = a.AssignmentId ?? a.ResponseId ?? a.DiwanTransactionId ?? a.StartOrderId ?? a.DesignApprovalId ?? a.ScheduleProjectId
                              ?? a.QualityProjectId ?? a.ProjectId ?? 0,
                    RequestId = a.AssignmentId != null ? a.Assignment!.RequestId
                        : a.ResponseId != null ? a.Response!.Assignment.RequestId
                        : a.DiwanTransactionId != null ? a.DiwanTransaction!.Response.Assignment.RequestId
                        : a.StartOrderId != null ? a.StartOrder!.Response.Assignment.RequestId
                        : a.DesignApprovalId != null ? a.DesignApproval!.Version.Drawing.Project.RequestId
                        : a.ScheduleProjectId != null ? a.ScheduleProject!.RequestId
                        : a.QualityProjectId != null ? a.QualityProject!.RequestId
                        : a.Project!.RequestId,
                    Role = a.SignerRole,
                    SortOrder = a.SortOrder,
                    Decision = a.Decision,
                    DecidedAt = a.DecidedAt,
                    OwnerWaiting = a.AssignmentId != null ? a.Assignment!.Status == StudyDocumentStatus.PendingApproval
                        : a.ResponseId != null ? a.Response!.Status == StudyDocumentStatus.PendingApproval
                        : a.DiwanTransactionId != null ? a.DiwanTransaction!.Stage == StudyDiwanStage.AtBranchHead
                        : a.StartOrderId != null ? a.StartOrder!.Status == StudyDocumentStatus.PendingApproval
                        : a.DesignApprovalId != null ? a.DesignApproval!.Decision == StudyDecision.Pending
                        : a.ScheduleProjectId != null ? a.ScheduleProject!.Status == StudyProjectStatus.Running
                            && a.ScheduleProject.QualityPhase == StudyQualityPhase.ScheduleUploaded && a.ScheduleProject.ScheduleApprovedAt == null
                        : a.QualityProjectId != null ? a.QualityProject!.Status == StudyProjectStatus.Running
                            && a.QualityProject.QualityPhase == StudyQualityPhase.QualityControl && a.QualityProject.QualityApprovedAt != null
                        : a.Project!.Status == StudyProjectStatus.Running && a.Project.QualityPhase == StudyQualityPhase.Archived,
                    SentAt = a.ProjectId != null ? a.Project!.ArchivedAt
                        : a.ScheduleProjectId != null ? a.ScheduleProject!.ScheduleSubmittedAt
                        : a.QualityProjectId != null ? a.QualityProject!.QualityReferredAt : null
                })
                .Where(s => ids.Contains(s.RequestId));
        }

        /// <summary>السطر الذي ينتظر القرار الآن في كل مستند: أول سطر بلا قرار في مستند ينتظر التواقيع</summary>
        public static IEnumerable<Sign> CurrentlyWaiting(IEnumerable<Sign> signs) =>
            signs.Where(s => s.OwnerWaiting && s.Decision == StudyDecision.Pending)
                .GroupBy(s => (s.Owner, s.OwnerId))
                .Select(g => g.OrderBy(s => s.SortOrder).First());

        public static int DaysSince(DateTime from) => Math.Max(0, (DateTime.Today - from.Date).Days);
    }
}
