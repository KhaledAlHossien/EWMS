using Application.Common;
using Application.Features.CentralStudies.Projects;
using Application.Interfaces.CentralStudies;
using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;

namespace Application.Features.CentralStudies.Schedules
{
    /// <summary>ما تتشاركه عمليات الجدول الزمني لتنفيذ المشروع: تحميل المشروع بحدّ الرؤية، تواقيعه وسطر من يقرّر الآن، وهل تسليم المشروع قيد التوقيع، والإشعارات</summary>
    public class StudyScheduleSupport
    {
        private readonly IStudyApprovalService _approvals;
        private readonly IStudyProjectService _service;
        private readonly StudyKit _kit;
        private readonly StudyProjectSupport _projects;

        public StudyScheduleSupport(IStudyApprovalService approvals, IStudyProjectService service, StudyKit kit, StudyProjectSupport projects)
        {
            _approvals = approvals;
            _service = service;
            _kit = kit;
            _projects = projects;
        }

        /// <summary>المشروع (فرعه أولاً) لمن يرى مخططه، وإلا 403</summary>
        public async Task<StudyProject> LoadForViewAsync(int projectId, Viewer viewer)
        {
            var project = await _projects.LoadAsync(projectId, viewer);
            if (!StudyScheduleRules.CanView(viewer, project.BranchId, ProjectScope.For(viewer, project).IsFull))
                throw new UnauthorizedAccessException("لا تملك صلاحية عرض الجدول الزمني لتنفيذ المشروع لهذا المشروع");
            return project;
        }

        /// <summary>
        /// سطر التوقيع الذي يستطيع المستخدم أن يقرّره الآن في الجدول الزمني لتنفيذ المشروع (لـ Schedule/{id}/Approve|Return):
        /// الفرع أولاً (403)، ثم حالة المشروع (400)، ثم لا سطر له الآن = 403 بمن ينتظر التوقيع.
        /// </summary>
        public async Task<int> RowToDecideAsync(int projectId, Viewer viewer)
        {
            var project = await _projects.LoadAsync(projectId, viewer);
            StudyScheduleRules.EnsureDecisionAllowed(project, await HandoverPendingAsync(project.Id));
            var owner = ApprovalOwner.OfSchedule(project);
            var rows = await _approvals.GetForOwnerAsync(StudyEntityType.ExecutionSchedule, project.Id);
            var mine = rows.FirstOrDefault(r => StudyKit.CanDecide(viewer, r, rows, owner));
            if (mine != null) return mine.Id;
            var next = rows.Where(r => r.Decision == StudyDecision.Pending).OrderBy(r => r.SortOrder).FirstOrDefault()
                       ?? throw new InvalidOperationException("لا سطور توقيع معلّقة للجدول الزمني لتنفيذ المشروع — أكّده التخطيط من جديد");
            throw new UnauthorizedAccessException(Approvals.StudyApprovalDecider.Explain(viewer, next, rows, owner));
        }

        /// <summary>
        /// اكتملت تواقيع المخطط أو رُفض: الموافقة تُشعر مكتب الطباعة والأرشفة أن يطبع المخططات، والرفض يعيده إلى التخطيط بسببه.
        /// ويُشعَر في الحالتين رافعو المخطط ومن يدير مراحل العمل ومدير المشروع.
        /// </summary>
        public async Task NotifyDecidedAsync(int projectId, bool approved, string? reason, StudySignerRole lastRole)
        {
            // المشروع بطلبه وفرع دراسته (المسار يحدد من يدير مراحل العمل) — سطر التوقيع يحمّله بفرعه فقط
            var project = await _service.GetByIdAsync(projectId) ?? throw new KeyNotFoundException("المشروع غير موجود");
            var label = $"{project.Code} — {project.Name}";
            if (approved)
            {
                await _kit.NotifyHoldersAsync(StudyPermissions.ArchiveDrawings, project.BranchId, null, "مخططات مشروع جاهزة للطباعة والأرشفة",
                    $"اكتملت تواقيع الجدول الزمني لتنفيذ المشروع {label}: اطبع مخططاته وأرشفها ثم أكّد الخطوة",
                    StudyEntityType.Project, project.Id, relatedEntityType: StudyKit.ArchiveNotice);
                await NotifyUploadersAsync(project, "اعتُمد الجدول الزمني لتنفيذ المشروع",
                    $"اكتملت تواقيع الجدول الزمني لتنفيذ المشروع {label}: الخطوة التالية الطباعة والأرشفة");
                await _projects.NotifyPlanManagersAsync(project, "اعتُمد الجدول الزمني لتنفيذ المشروع",
                    $"اكتملت تواقيع الجدول الزمني لتنفيذ المشروع {label}: الخطوة التالية الطباعة والأرشفة ثم تسليم المشروع");
                return;
            }
            var who = StudyRules.Name(lastRole);
            await NotifyUploadersAsync(project, "أُعيد الجدول الزمني لتنفيذ المشروع",
                $"أعاد {who} الجدول الزمني لتنفيذ المشروع {label}: {reason} — استبدله ثم أكّده من جديد");
            await _projects.NotifyPlanManagersAsync(project, "أُعيد الجدول الزمني لتنفيذ المشروع",
                $"أعاد {who} الجدول الزمني لتنفيذ المشروع {label}: {reason}");
        }

        /// <summary>يبدأ تواقيع المخطط بعد تأكيده: سطور بحسب المسار (تستبدل السابقة) — يحفظها حفظ المشروع التالي</summary>
        public async Task ResetApprovalsAsync(StudyProject project) =>
            await _kit.ResetApprovalsAsync(StudyEntityType.ExecutionSchedule, project.Id, await _service.GetTrackAsync(project.Id));

        public async Task<bool> HandoverPendingAsync(int projectId) =>
            StudyScheduleRules.IsHandoverPending((await _approvals.GetForOwnerAsync(StudyEntityType.Project, projectId)).Select(r => r.Decision));

        /// <summary>من يرفع المخطط: حاملو UploadStudyExecutionSchedule في فرع المشروع (التخطيط وإدارة المشاريع)</summary>
        public Task NotifyUploadersAsync(StudyProject project, string title, string message) =>
            _kit.NotifyHoldersAsync(StudyPermissions.UploadSchedule, project.BranchId, null, title, message, StudyEntityType.Project, project.Id);

        public static StudyScheduleFileKind KindOf(int kind) =>
            Enum.IsDefined(typeof(StudyScheduleFileKind), kind)
                ? (StudyScheduleFileKind)kind
                : throw new ArgumentException("نوع ملف الجدول غير معروف — 1 PDF أو 2 XML");
    }
}
