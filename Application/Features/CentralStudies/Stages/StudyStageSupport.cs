using Application.Common;
using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using Application.Interfaces.CentralStudies;
using Application.Interfaces.Organization;
using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;

namespace Application.Features.CentralStudies.Stages
{
    /// <summary>الدوال المشتركة بين عمليات Stages (تحميل السجل، التحويل إلى DTO، الأعلام…) — منقولة من المعالج الواحد القديم</summary>
    public class StudyStageSupport
    {
        private readonly IStudyStageService _service;
        private readonly IStudyProjectService _projects;
        private readonly IDepartmentService _departments;
        private readonly IOfficeService _offices;
        private readonly StudyKit _kit;
        private readonly QualityReports.StudyQualityReportSupport _reports;

        public StudyStageSupport(IStudyStageService service, IStudyProjectService projects, IDepartmentService departments, IOfficeService offices, StudyKit kit,
            QualityReports.StudyQualityReportSupport reports)
        {
            _reports = reports;
            _service = service;
            _projects = projects;
            _departments = departments;
            _offices = offices;
            _kit = kit;
        }

        /// <summary>
        /// القسم المسؤول (قرار المستخدم 2026-12-01) — مهام المرحلة يديرها قسمها المسؤول، فلا تبقى مرحلة لا يديرها أحد:
        /// مرحلة ضبط الجودة = قسم ضبط الجودة دائماً (الفارغ يُملأ بقسم من يضيفها إن كان منه، أو بقسم الجودة الوحيد)؛
        /// مرحلة عمل: ليست لضبط الجودة، وفي الفرع الجغرافي = قسم التنسيق والارتباط دائماً (الفارغ يُملأ بالقسم المختص في أمر البدء،
        /// أو بقسم التنسيق الوحيد)، وفي المركزية = أي قسم من فرعه غير التنسيق والارتباط، أو فارغ.
        /// </summary>
        public async Task<int?> ResolveResponsibleAsync(int? departmentId, StudyProject project, bool qualityStage, Viewer viewer)
        {
            if (departmentId is int id)
            {
                var department = await _departments.GetByIdAsync(id) ?? throw new KeyNotFoundException("القسم المسؤول غير موجود");
                if (department.BranchId != project.BranchId) throw new InvalidOperationException("القسم المسؤول يجب أن يكون من أقسام فرع المشروع");
            }
            var quality = await _kit.QualityDepartmentsAsync(project.BranchId);
            if (qualityStage)
            {
                if (departmentId is int chosenQuality)
                    return quality.Contains(chosenQuality) ? chosenQuality
                        : throw new InvalidOperationException("مراحل ضبط الجودة يتولاها قسم ضبط الجودة");
                if (viewer.User.DepartmentId is int own && quality.Contains(own)) return own;
                return quality.Count switch
                {
                    1 => quality.First(),
                    0 => throw new InvalidOperationException(
                        "لا قسم لضبط الجودة في فرع الدراسة — امنح رئيسه صلاحية «التوقيع بصفة ضبط الجودة» أولاً"),
                    _ => throw new InvalidOperationException("حدد القسم المسؤول من أقسام ضبط الجودة")
                };
            }
            if (departmentId is int work && quality.Contains(work))
                throw new InvalidOperationException("لا يتولى ضبط الجودة مراحل العمل — له خطوته بعد إحالة المشروع إليه");
            var coordination = await _kit.CoordinationDepartmentsAsync(project.BranchId);
            if (await _kit.TrackOfAsync(project) != StudyTrack.Coordination)
            {
                if (departmentId is int central && coordination.Contains(central))
                    throw new InvalidOperationException("لا يتولى التنسيق والارتباط مراحل مشاريع المركزية — اختر قسماً آخر");
                return departmentId;
            }
            if (departmentId is int chosen)
                return coordination.Contains(chosen) ? chosen
                    : throw new InvalidOperationException("مراحل مشروع الفرع الجغرافي يتولاها قسم التنسيق والارتباط");
            if (project.StartOrder?.CompetentDepartmentId is int competent && coordination.Contains(competent)) return competent;
            return coordination.Count switch
            {
                1 => coordination.First(),
                0 => throw new InvalidOperationException(
                    "لا قسم للتنسيق والارتباط في فرع الدراسة — امنح رئيسه صلاحية «التوقيع بصفة التنسيق والارتباط» أولاً"),
                _ => throw new InvalidOperationException("حدد القسم المسؤول من أقسام التنسيق والارتباط")
            };
        }

        /// <summary>اسم مرحلة العمل: لا يتكرر في المشروع (ومنه أسماء مراحل المستندات)</summary>
        public static string EnsureUniqueName(string name, IEnumerable<ProjectStage> stages, int? excludeStageId = null)
        {
            var clean = name.Trim();
            if (stages.Any(s => s.Id != excludeStageId && string.Equals(s.Name.Trim(), clean, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException($"في المشروع مرحلة باسم «{clean}» — اختر اسماً آخر");
            return clean;
        }

        public static void EnsureStageOpen(ProjectStage s)
        {
            if (s.Status == StudyStageStatus.Closed) throw new InvalidOperationException("المرحلة مغلقة — أعد فتحها أولاً");
        }

        public async Task<StageTaskDto> TaskDetailAsync(int id, Viewer viewer) =>
            await TaskDtoAsync(await _service.GetTaskAsync(id) ?? throw new KeyNotFoundException("المهمة غير موجودة"), viewer);

        /// <summary>
        /// الجهة من فريق المشروع: قسم مشارك، مكتب من قسم مشارك، أو عضو في الفريق.
        /// وللمرحلة ذات القسم المسؤول (2026-11-10) تُسنَد مهامها إلى قسمها فقط: القسم نفسه أو مكتب منه أو عضو فريق من قسمه؛
        /// مدير النظام والمراحل بلا قسم مسؤول كما كانت.
        /// مرحلة ضبط الجودة مستثناة (قرار المستخدم 2026-12-02): يُسند قسم الجودة مهامها إلى أي قسم مشارك أو مكتب منه أو عضو
        /// في الفريق، لأن مراجعته تطلب التصحيح من الأقسام التي عملت. إدارة مهامها تبقى لقسم الجودة وحده.
        /// </summary>
        public async Task ValidateTargetAsync(StudyTaskFormDto dto, ProjectStage stage, Viewer viewer)
        {
            var projectId = stage.ProjectId;
            if (!viewer.IsSuperAdmin && !stage.IsQualityControl && stage.ResponsibleDepartmentId is int responsible)
                await EnsureTargetInResponsibleDepartmentAsync(dto, projectId, responsible);
            switch ((StudyTaskTarget)dto.TargetType)
            {
                case StudyTaskTarget.Department:
                    if (!await _projects.DepartmentParticipatesAsync(projectId, dto.DepartmentId!.Value))
                        throw new InvalidOperationException("القسم غير مشارك في المشروع — أضفه أولاً");
                    break;
                case StudyTaskTarget.Office:
                    var office = await _offices.GetByIdAsync(dto.OfficeId!.Value) ?? throw new KeyNotFoundException("المكتب غير موجود");
                    if (!await _projects.DepartmentParticipatesAsync(projectId, office.DepartmentId))
                        throw new InvalidOperationException("قسم المكتب غير مشارك في المشروع — أضفه أولاً");
                    break;
                default:
                    if (!await _projects.IsMemberAsync(projectId, dto.AssigneeUserId!.Value))
                        throw new InvalidOperationException("الموظف ليس عضواً في فريق المشروع");
                    break;
            }
        }

        private async Task EnsureTargetInResponsibleDepartmentAsync(StudyTaskFormDto dto, int projectId, int responsibleDepartmentId)
        {
            const string message = "تُسنَد مهام المرحلة إلى القسم المسؤول عنها (قسمه ومكاتبه وأعضائه) فقط";
            switch ((StudyTaskTarget)dto.TargetType)
            {
                case StudyTaskTarget.Department:
                    if (dto.DepartmentId != responsibleDepartmentId) throw new InvalidOperationException(message);
                    break;
                case StudyTaskTarget.Office:
                    var office = await _offices.GetByIdAsync(dto.OfficeId!.Value) ?? throw new KeyNotFoundException("المكتب غير موجود");
                    if (office.DepartmentId != responsibleDepartmentId) throw new InvalidOperationException(message);
                    break;
                default:
                    if (!await _projects.IsMemberOfDepartmentAsync(projectId, dto.AssigneeUserId!.Value, responsibleDepartmentId))
                        throw new InvalidOperationException(message);
                    break;
            }
        }

        /// <summary>
        /// حدّ الرؤية (2026-11-10): مرحلة قسمه يراها كل موظفيه، وغيرها فقط إن كان فيها مهمة يراها؛ وإلا 403 لا قائمة فارغة
        /// </summary>
        public async Task EnsureStageVisibleAsync(ProjectScope scope, ProjectStage stage)
        {
            if (scope.OwnsStage(stage.ResponsibleDepartmentId)) return;
            var withTasks = await _service.GetStageIdsWithTasksAsync([stage.ProjectId], scope.TaskFilter()!);
            if (!withTasks.Contains(stage.Id)) throw new UnauthorizedAccessException("لا تملك صلاحية عرض هذه المرحلة");
        }

        /// <summary>المراحل التي يراها المستخدم من مراحل مشروع (الكل لصاحب الرؤية الكاملة)</summary>
        public async Task<List<ProjectStage>> VisibleStagesAsync(StudyProject project, IReadOnlyList<ProjectStage> stages, Viewer viewer)
        {
            var scope = ProjectScope.For(viewer, project);
            if (scope.IsFull) return stages.ToList();
            var withTasks = await _service.GetStageIdsWithTasksAsync([project.Id], scope.TaskFilter()!);
            return stages.Where(s => scope.CanSeeStage(s.ResponsibleDepartmentId, s.Id, withTasks)).ToList();
        }

        public static void ApplyTarget(StudyTaskFormDto dto, StageTask t)
        {
            t.TargetType = (StudyTaskTarget)dto.TargetType;
            t.DepartmentId = t.TargetType == StudyTaskTarget.Department ? dto.DepartmentId : null;
            t.OfficeId = t.TargetType == StudyTaskTarget.Office ? dto.OfficeId : null;
            t.AssigneeUserId = t.TargetType == StudyTaskTarget.User ? dto.AssigneeUserId : null;
        }

        public async Task<ProjectStageDto> StageDetailAsync(int id, Viewer viewer)
        {
            var stage = await _service.GetStageAsync(id) ?? throw new KeyNotFoundException("المرحلة غير موجودة");
            return StageDto(stage, stage.Project, viewer, await _kit.PlanAccessAsync(viewer, stage.Project));
        }

        /// <param name="access">StudyKit.PlanAccessAsync للمشروع — يُحسب مرة لكل مشروع</param>
        public ProjectStageDto StageDto(ProjectStage stage, StudyProject project, Viewer viewer, StudyRules.PlanAccess access)
        {
            var dto = _kit.Mapper.Map<ProjectStageDto>(stage);
            dto.CanAddTask = IsOpen(project) && stage.Status != StudyStageStatus.Closed
                && StudyRules.CanManageStage(access, StudyRules.StagePhase(project), stage.IsQualityControl)
                && StudyRules.InScope(viewer, project.BranchId) && viewer.Has("CreateStudyTask")
                && StudyRules.CanManageStageTasks(viewer, stage.ResponsibleDepartmentId);
            dto.CanChangeEndDate = StudyEndDateRules.CanChangeStage(viewer, project, stage, access);
            return dto;
        }

        public async Task<StageTaskDto> TaskDtoAsync(StageTask t, Viewer viewer)
        {
            var dto = _kit.Mapper.Map<StageTaskDto>(t);
            var editable = IsOpen(t.Stage.Project) && t.Stage.Status != StudyStageStatus.Closed;
            // التعديل والحذف لمدير النظام أو القسم المسؤول عن المرحلة فقط، وبقاعدة مسار المشروع (تحديث الإنجاز بقاعدته الخاصة أدناه)
            dto.CanEdit = editable && viewer.Has("EditStudyTask") && StudyRules.InScope(viewer, t.Stage.Project.BranchId)
                && StudyRules.CanManageStageTasks(viewer, t.Stage.ResponsibleDepartmentId)
                && StudyRules.CanManageStage(await _kit.PlanAccessAsync(viewer, t.Stage.Project), StudyRules.StagePhase(t.Stage.Project), t.Stage.IsQualityControl);
            dto.CanUpdateProgress = editable && viewer.Has(StudyPermissions.UpdateTaskProgress) && IsTarget(viewer, t);
            dto.CanChangeEndDate = dto.CanEdit && t.Status != StudyTaskStatus.Done;
            // مهمة رفع تقرير ضبط الجودة الإلزامية: لا تُحذف، وتكتمل برفع التقرير
            dto.CanDelete = dto.CanEdit && !t.IsQualityReport && viewer.Has("DeleteStudyTask");
            if (t.IsQualityReport)
            {
                dto.QualityReport = await _reports.CurrentDtoAsync(t.Stage.Project);
                dto.CanUploadReport = QualityReports.StudyQualityReportRules.CanUpload(IsTarget(viewer, t),
                    viewer.Has(StudyPermissions.UpdateTaskProgress), t.Stage.Project, t.Stage) && StudyRules.InScope(viewer, t.Stage.Project.BranchId);
            }
            return dto;
        }

        /// <summary>قائمة مهام بأعلامها (بالتتابع: سياق قاعدة البيانات واحد، والمسار وأقسام التنسيق محفوظة لكل مشروع وفرع)</summary>
        public async Task<List<StageTaskDto>> TaskDtosAsync(IEnumerable<StageTask> tasks, Viewer viewer)
        {
            var list = new List<StageTaskDto>();
            foreach (var task in tasks) list.Add(await TaskDtoAsync(task, viewer));
            return list;
        }

        public static bool IsOpen(StudyProject p) => p.Status is StudyProjectStatus.Running or StudyProjectStatus.Suspended;

        /// <summary>
        /// المهمة مسندة إلى المستخدم أو مكتبه أو قسمه. مهمة القسم لكل موظفيه، في مكاتبه وبلا مكتب (قرار المستخدم 2026-12-09؛
        /// كانت لموظفيه المباشرين بلا مكتب فلم يرها موظفو المكاتب). ProjectScope.TaskFilter و GetAssignedAsync بالقاعدة نفسها.
        /// </summary>
        public static bool IsTarget(Viewer viewer, StageTask t) =>
            viewer.IsSuperAdmin
            || (t.TargetType == StudyTaskTarget.User && t.AssigneeUserId == viewer.Id)
            || (t.TargetType == StudyTaskTarget.Office && t.OfficeId != null && t.OfficeId == viewer.User.OfficeId)
            || (t.TargetType == StudyTaskTarget.Department && t.DepartmentId != null && t.DepartmentId == viewer.User.DepartmentId);

        public static void EnsureOpen(StudyProject p)
        {
            if (!IsOpen(p)) throw new InvalidOperationException("المشروع مكتمل أو ملغى — لا تُعدَّل مراحله ومهامه");
        }

        public async Task<ProjectStage> LoadStageAsync(int id, Viewer viewer)
        {
            var stage = await _service.GetStageAsync(id) ?? throw new KeyNotFoundException("المرحلة غير موجودة");
            StudyRules.EnsureInScope(viewer, stage.Project.BranchId);
            return stage;
        }

        public async Task<StudyProject> LoadProjectAsync(int id, Viewer viewer)
        {
            var project = await _projects.GetByIdAsync(id) ?? throw new KeyNotFoundException("المشروع غير موجود");
            StudyRules.EnsureInScope(viewer, project.BranchId);
            return project;
        }

        public async Task LogAsync(int projectId, StudyEntityType type, int id, StudyLogAction action, string title, string? details = null) =>
            await _kit.LogAsync(await _projects.GetRequestIdAsync(projectId), type, id, action, title, details);
    }
}
