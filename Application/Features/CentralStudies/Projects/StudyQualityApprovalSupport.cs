using Application.Common;
using Application.Features.CentralStudies.Schedules;
using Application.Features.EngineeringSupervision;
using Application.Interfaces.CentralStudies;
using Application.Interfaces.Identity;
using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;

namespace Application.Features.CentralStudies.Projects
{
    /// <summary>
    /// توقيعا اعتماد خطوة ضبط الجودة (قرار المستخدم 2026-12-12، المساران): قسم الجودة يعتمد (QualityApprove يوقّع سطره مباشرة)
    /// ثم رئيس الفرع يوقّع (StudyQualityApprovals). يبقى المشروع في الخطوة 2 بينهما (مراحله مقفلة)؛ توقيع رئيس الفرع ينقله إلى 3
    /// (الجدول الزمني لتنفيذ المشروع)، ورفضه يعيده إلى ضبط الجودة بسببه. السطور في StudyApprovals (المالك QualityProjectId).
    /// </summary>
    public class StudyQualityApprovalSupport
    {
        private readonly IStudyApprovalService _approvals;
        private readonly IStudyProjectService _service;
        private readonly IUserSignatureService _signatures;
        private readonly StudyKit _kit;
        private readonly StudyProjectSupport _projects;
        private readonly StudyScheduleSupport _schedule;
        private readonly SupervisionStudyNotices _supervision;

        public StudyQualityApprovalSupport(IStudyApprovalService approvals, IStudyProjectService service, IUserSignatureService signatures,
            StudyKit kit, StudyProjectSupport projects, StudyScheduleSupport schedule, SupervisionStudyNotices supervision)
        {
            _supervision = supervision;
            _approvals = approvals;
            _service = service;
            _signatures = signatures;
            _kit = kit;
            _projects = projects;
            _schedule = schedule;
        }

        /// <summary>
        /// سطرا الاعتماد من جديد (يستبدلان جولة سابقة): سطر ضبط الجودة موقَّع بمن اعتمد الآن ونسخة توقيعه، وسطر رئيس الفرع معلّق.
        /// يحفظهما حفظ المشروع التالي (السياق نفسه).
        /// </summary>
        public async Task StartAsync(StudyProject project, Viewer viewer, DateTime now)
        {
            var rows = StudyRules.BuildApprovalRows(StudyEntityType.QualityApproval, project.Id);
            var quality = rows.First(r => r.SignerRole == StudySignerRole.QualityControl);
            quality.Decision = StudyDecision.Approved;
            quality.SignerUserId = viewer.Id;
            quality.JobTitle = viewer.User.Role?.Name;
            quality.SignatureId = await _signatures.GetCurrentIdAsync(viewer.Id);
            quality.DecidedAt = now;
            await _approvals.ReplaceForOwnerAsync(StudyEntityType.QualityApproval, project.Id, rows);
        }

        /// <summary>
        /// سطر الاعتماد الذي يستطيع المستخدم أن يقرّره الآن (QualityBranchHead/{id}/Approve|Return): الفرع أولاً (403)،
        /// ثم حالة المشروع (400)، ثم لا سطر له = 403 بالسبب.
        /// </summary>
        public async Task<int> RowToDecideAsync(int projectId, Viewer viewer)
        {
            var project = await _projects.LoadAsync(projectId, viewer);
            if (project.Status != StudyProjectStatus.Running) throw new InvalidOperationException("المشروع غير جارٍ");
            if (!StudyRules.AwaitingBranchHeadQuality(project))
                throw new InvalidOperationException("المشروع ليس بانتظار توقيع رئيس الفرع على اعتماد ضبط الجودة");
            var owner = ApprovalOwner.OfQuality(project);
            var rows = await _approvals.GetForOwnerAsync(StudyEntityType.QualityApproval, project.Id);
            var mine = rows.FirstOrDefault(r => StudyKit.CanDecide(viewer, r, rows, owner));
            if (mine != null) return mine.Id;
            var next = rows.Where(r => r.Decision == StudyDecision.Pending).OrderBy(r => r.SortOrder).FirstOrDefault()
                       ?? throw new InvalidOperationException("لا سطر توقيع معلّق لاعتماد ضبط الجودة — يعتمده قسم الجودة من جديد");
            throw new UnauthorizedAccessException(Approvals.StudyApprovalDecider.Explain(viewer, next, rows, owner));
        }

        /// <summary>
        /// القرار النهائي على المشروع (من StudyApprovalDecider): الموافقة = الخطوة 3، والرفض = عودة إلى ضبط الجودة (يُمسح اعتمادها)
        /// </summary>
        public static void ApplyFinal(StudyProject project, bool approved, string? reason, DateTime now)
        {
            if (approved)
            {
                // إصدار بعد الأول (مشروع أُعيد فتحه): يكتمل هنا بلا الجدول الزمني والطباعة والأرشفة والتسليم (2026-12-20)
                if (StudyRules.CompletesAtQuality(project)) StudyRules.CompleteVersion(project, now);
                else project.QualityPhase = StudyQualityPhase.QualityApproved;
                project.QualityBranchHeadApprovedAt = now;
            }
            else
            {
                project.QualityApprovedAt = null;
                project.QualityApprovedByUserId = null;
                project.QualitySignatureId = null;
                project.QualityBranchHeadReturnedAt = now;
                project.QualityBranchHeadReturnReason = reason;
            }
            project.UpdatedAt = now;
        }

        /// <summary>اعتمد قسم الجودة: لرئيس الفرع (صاحب السطر التالي)</summary>
        public async Task NotifyBranchHeadAsync(StudyProject project) =>
            await _kit.NotifyNextSignersAsync(ApprovalOwner.OfQuality(project));

        /// <summary>
        /// قرار رئيس الفرع: الموافقة تُشعر رافعي المخطط ومديري خطة العمل ومدير المشروع وإدارة التصميم (الخطوة التالية الجدول الزمني لتنفيذ المشروع)؛
        /// والرفض يُشعر قسم ضبط الجودة ومدير المشروع بالسبب
        /// </summary>
        public async Task NotifyDecidedAsync(int projectId, bool approved, string? reason)
        {
            // المشروع بطلبه وأمر بدئه (المسار يحدد من يدير مراحل العمل) — سطر التوقيع يحمّله بفرعه فقط
            var project = await _service.GetByIdAsync(projectId) ?? throw new KeyNotFoundException("المشروع غير موجود");
            var label = $"{project.Code} — {project.Name}";
            if (!approved)
            {
                await _kit.NotifyHoldersAsync(StudyPermissions.SignAsQualityControl, project.BranchId, null,
                    "أعاد رئيس الفرع اعتماد ضبط الجودة",
                    $"أعاد رئيس الفرع اعتماد ضبط الجودة للمشروع {label}: {reason} — راجع مراحل الجودة ثم اعتمد من جديد",
                    StudyEntityType.Project, project.Id, StudyRules.ManagerRecipients(project));
                return;
            }
            if (StudyRules.CompletesAtQuality(project))
            {
                await _service.CompleteRevisionAsync(project.Id, project.Version, DateTime.Now);
                await _service.SaveAsync();
                var done = $"وقّع رئيس الفرع اعتماد ضبط الجودة للمشروع {label}: اكتمل الإصدار V{project.Version}";
                await _projects.NotifyPlanManagersAsync(project, "اكتمل إصدار مشروع دراسات", done);
                await _kit.NotifyBranchHeadsAsync(project, "اكتمل إصدار مشروع دراسات", $"اكتمل الإصدار V{project.Version}");
                await _supervision.DeliveredAsync(project);
                return;
            }
            const string next = "الخطوة التالية رفع الجدول الزمني لتنفيذ المشروع من التخطيط وإدارة المشاريع، ثم تواقيع اعتماده، ثم الطباعة والأرشفة وتسليم المشروع";
            await _schedule.NotifyUploadersAsync(project, "مشروع بانتظار الجدول الزمني لتنفيذ المشروع",
                $"وقّع رئيس الفرع اعتماد ضبط الجودة للمشروع {label}: ارفع الجدول الزمني لتنفيذ المشروع (ملفي PDF وXML) ثم أكّده");
            await _projects.NotifyPlanManagersAsync(project, "اعتُمدت خطوة ضبط الجودة",
                $"اعتمد ضبط الجودة ورئيس الفرع المشروع {label}: {next}");
            // إدارة التصميم تُعلَم كإدارة المشاريع (2026-12-10): حاملو SignStudyAsDesignManagement في فرع المشروع
            await _kit.NotifyHoldersAsync(StudyPermissions.SignAsDesignManagement, project.BranchId, null,
                "اعتُمدت خطوة ضبط الجودة", $"اعتمد ضبط الجودة ورئيس الفرع المشروع {label}: {next}",
                StudyEntityType.Project, project.Id);
        }
    }
}
