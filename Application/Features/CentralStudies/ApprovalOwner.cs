using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;

namespace Application.Features.CentralStudies
{
    /// <summary>
    /// مستند يُعتمد بالتواقيع كما يراه سير الاعتماد: الفرع، القسم المعني بصفته (المتابع/المختص/المرسل)، وهل ينتظر التواقيع.
    /// </summary>
    public sealed record ApprovalOwner(
        StudyEntityType Type, int Id, int RequestId, int BranchId, int? RoleDepartmentId,
        bool Pending, string Number, int CreatedByUserId)
    {
        public static ApprovalOwner Of(StudyAssignment a) =>
            new(StudyEntityType.Assignment, a.Id, a.RequestId, a.Request.BranchId, null,
                a.Status == StudyDocumentStatus.PendingApproval, a.AssignmentNumber, a.CreatedByUserId);

        public static ApprovalOwner Of(StudyAssignmentResponse r) =>
            new(StudyEntityType.Response, r.Id, r.Assignment.RequestId, r.Assignment.Request.BranchId, r.Assignment.FollowingDepartmentId,
                r.Status == StudyDocumentStatus.PendingApproval, $"رد على {r.Assignment.AssignmentNumber}", r.CreatedByUserId);

        public static ApprovalOwner Of(StudyStartOrder o) =>
            new(StudyEntityType.StartOrder, o.Id, o.Response.Assignment.RequestId, o.Response.Assignment.Request.BranchId, o.CompetentDepartmentId,
                o.Status == StudyDocumentStatus.PendingApproval, o.OrderNumber, o.CreatedByUserId);

        public static ApprovalOwner Of(StudyDiwanTransaction t) =>
            new(StudyEntityType.DiwanTransaction, t.Id, t.Response.Assignment.RequestId, t.Response.Assignment.Request.BranchId, null,
                t.Status == StudyDocumentStatus.PendingApproval, t.TransactionNumber, t.CreatedByUserId);

        public static ApprovalOwner Of(DesignApproval d, int requestId) =>
            new(StudyEntityType.DesignApproval, d.Id, requestId, d.Version.Drawing.Project.BranchId, d.Version.Drawing.DepartmentId,
                d.Decision == StudyDecision.Pending, d.CdaNumber, d.CreatedByUserId);

        /// <summary>المشروع «ينتظر» ما دام جارياً أو معلّقاً (تأكيد الطباعة والأرشفة يُنشئ سطور توقيع تسليم المشروع)</summary>
        public static ApprovalOwner Of(StudyProject p, int requestId) =>
            new(StudyEntityType.Project, p.Id, requestId, p.BranchId, null,
                p.Status is StudyProjectStatus.Running or StudyProjectStatus.Suspended, p.Code, p.CreatedByUserId);

        /// <summary>
        /// الجدول الزمني لتنفيذ المشروع (2026-12-10): «ينتظر» بعد تأكيد رفعه (الخطوة 4) حتى يكتمل اعتماده؛ والمنشئ = من أكّده
        /// </summary>
        public static ApprovalOwner OfSchedule(StudyProject p) =>
            new(StudyEntityType.ExecutionSchedule, p.Id, p.RequestId, p.BranchId, null,
                p.Status == StudyProjectStatus.Running && p.QualityPhase == StudyQualityPhase.ScheduleUploaded && p.ScheduleApprovedAt == null,
                p.Code, p.ScheduleSubmittedByUserId ?? p.CreatedByUserId);

        /// <summary>
        /// اعتماد خطوة ضبط الجودة (2026-12-12): «ينتظر» بعد اعتماد قسم الجودة (الخطوة 2 مع QualityApprovedAt) حتى يوقّع رئيس الفرع؛
        /// والمنشئ = من اعتمد الجودة
        /// </summary>
        public static ApprovalOwner OfQuality(StudyProject p) =>
            new(StudyEntityType.QualityApproval, p.Id, p.RequestId, p.BranchId, null,
                p.Status == StudyProjectStatus.Running && StudyRules.AwaitingBranchHeadQuality(p),
                p.Code, p.QualityApprovedByUserId ?? p.CreatedByUserId);

        /// <summary>من سطر محمَّل مع مستنده (IStudyApprovalService.GetWithOwnerAsync / GetPendingAsync)</summary>
        public static ApprovalOwner Of(StudyApproval row) =>
            row.Assignment != null ? Of(row.Assignment)
            : row.Response != null ? Of(row.Response)
            : row.StartOrder != null ? Of(row.StartOrder)
            : row.DesignApproval != null ? Of(row.DesignApproval, row.DesignApproval.Version.Drawing.Project.RequestId)
            : row.Project != null ? Of(row.Project, row.Project.RequestId)
            : row.DiwanTransaction != null ? Of(row.DiwanTransaction)
            : row.ScheduleProject != null ? OfSchedule(row.ScheduleProject)
            : row.QualityProject != null ? OfQuality(row.QualityProject)
            : throw new InvalidOperationException("سطر توقيع بلا مستند");
    }
}
