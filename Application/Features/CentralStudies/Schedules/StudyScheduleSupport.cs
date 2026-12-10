using Application.Common;
using Application.Features.CentralStudies.Projects;
using Application.Interfaces;
using Domain.Entities.CentralStudiesBranch;

namespace Application.Features.CentralStudies.Schedules
{
    /// <summary>ما تتشاركه عمليات مخطط التنفيذ الزمني: تحميل المشروع بحدّ الرؤية أو لقرار إدارة التصميم، وهل تسليم المشروع قيد التوقيع، وإشعار من يرفع المخطط</summary>
    public class StudyScheduleSupport
    {
        private readonly IStudyApprovalService _approvals;
        private readonly StudyKit _kit;
        private readonly StudyProjectSupport _projects;

        public StudyScheduleSupport(IStudyApprovalService approvals, StudyKit kit, StudyProjectSupport projects)
        {
            _approvals = approvals;
            _kit = kit;
            _projects = projects;
        }

        /// <summary>المشروع (فرعه أولاً) لمن يرى مخططه، وإلا 403</summary>
        public async Task<StudyProject> LoadForViewAsync(int projectId, Viewer viewer)
        {
            var project = await _projects.LoadAsync(projectId, viewer);
            if (!StudyScheduleRules.CanView(viewer, project.BranchId, ProjectScope.For(viewer, project).IsFull))
                throw new UnauthorizedAccessException("لا تملك صلاحية عرض مخطط التنفيذ الزمني لهذا المشروع");
            return project;
        }

        /// <summary>قرار إدارة التصميم (موافقة أو إعادة): الصلاحية والفرع (403)، ثم حالة المشروع (400)</summary>
        public async Task<StudyProject> LoadForDecisionAsync(int projectId, Viewer viewer)
        {
            StudyRules.Require(viewer, StudyPermissions.SignAsDesignManagement, "توافق على مخطط التنفيذ الزمني إدارة التصميم");
            var project = await _projects.LoadAsync(projectId, viewer);
            StudyScheduleRules.EnsureDecisionAllowed(project, await HandoverPendingAsync(project.Id));
            return project;
        }

        public async Task<bool> HandoverPendingAsync(int projectId) =>
            StudyScheduleRules.IsHandoverPending((await _approvals.GetForOwnerAsync(StudyEntityType.Project, projectId)).Select(r => r.Decision));

        /// <summary>من يرفع المخطط: حاملو UploadStudyExecutionSchedule في فرع المشروع (التخطيط وإدارة المشاريع)</summary>
        public Task NotifyUploadersAsync(StudyProject project, string title, string message) =>
            _kit.NotifyHoldersAsync(StudyPermissions.UploadSchedule, project.BranchId, null, title, message, StudyEntityType.Project, project.Id);

        public static StudyScheduleFileKind KindOf(int kind) =>
            Enum.IsDefined(typeof(StudyScheduleFileKind), kind)
                ? (StudyScheduleFileKind)kind
                : throw new ArgumentException("نوع ملف المخطط غير معروف — 1 PDF أو 2 XML");
    }
}
