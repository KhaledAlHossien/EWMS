using Application.Common;
using Application.DTOs.Response.CentralStudies;
using Application.Features.CentralStudies.Archives;
using Application.Features.CentralStudies.Schedules;
using Application.Interfaces.CentralStudies;
using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;
using FluentValidation;

namespace Application.Features.CentralStudies.Projects
{
    /// <summary>الدوال المشتركة بين عمليات Projects (تحميل السجل، التحويل إلى DTO، الأعلام…) — منقولة من المعالج الواحد القديم</summary>
    public class StudyProjectSupport
    {
        private readonly IStudyProjectService _service;
        private readonly IStudyStageService _stages;
        private readonly StudyKit _kit;
        private readonly QualityReports.StudyQualityReportSupport _reports;

        public StudyProjectSupport(IStudyProjectService service, IStudyStageService stages, StudyKit kit, QualityReports.StudyQualityReportSupport reports)
        {
            _reports = reports;
            _service = service;
            _stages = stages;
            _kit = kit;
        }

        public async Task<StudyProjectDto> ToDtoAsync(StudyProject e, Viewer viewer)
        {
            var dto = _kit.Mapper.Map<StudyProjectDto>(e);
            ApplyFlags(dto, viewer, await _kit.PlanAccessAsync(viewer, e));
            ProjectScope.For(viewer, e).Stamp(dto);
            return dto;
        }

        /// <summary>
        /// منسق مشروع الفرع الجغرافي = رئيس قسم التنسيق والارتباط (StudyKit.CoordinationHeadsAsync). المختار يجب أن يكون منهم؛
        /// بلا اختيار: من يحيل إن كان منهم، وإلا الرئيس الوحيد في الفرع، وإن تعدّدوا يُطلب الاختيار.
        /// </summary>
        public async Task<Domain.Entities.Identity.User> CoordinationManagerAsync(int branchId, int? chosenId, Viewer viewer)
        {
            var heads = await _kit.CoordinationHeadsAsync(branchId);
            if (chosenId is int id)
                return heads.FirstOrDefault(u => u.Id == id) ?? throw new InvalidOperationException(
                    "منسق مشروع الفرع الجغرافي هو رئيس قسم التنسيق والارتباط: من يملك صلاحية «التوقيع بصفة التنسيق والارتباط» في فرع الدراسة");
            if (heads.FirstOrDefault(u => u.Id == viewer.Id) is { } self) return self;
            return heads.Count switch
            {
                1 => heads[0],
                0 => throw new InvalidOperationException(
                    "لا رئيس لقسم التنسيق والارتباط في فرع الدراسة — امنح رئيس القسم صلاحية «التوقيع بصفة التنسيق والارتباط» أولاً"),
                _ => throw new InvalidOperationException(
                    $"حدد منسق المشروع من رؤساء التنسيق والارتباط: {string.Join("، ", heads.Select(u => u.FullName))}")
            };
        }

        /// <summary>رئيس القسم المشارك يعيّن موظفي قسمه فقط (مدير النظام بلا حدّ)</summary>
        public async Task<(ProjectDepartment Participation, StudyProject Project)> LoadParticipationForMembersAsync(int projectDepartmentId, Viewer viewer)
        {
            var participation = await _service.GetProjectDepartmentAsync(projectDepartmentId)
                ?? throw new KeyNotFoundException("القسم غير مشارك في المشروع");
            var project = await LoadAsync(participation.ProjectId, viewer);
            EnsureOpen(project);
            if (!StudyRules.InDepartment(viewer, participation.DepartmentId))
                throw new UnauthorizedAccessException("يعيّن رئيس القسم المشارك موظفي قسمه فقط");
            return (participation, project);
        }

        /// <summary>
        /// أعلام الأزرار من الـ DTO نفسه (حالة المشروع ومراحله وعدد مهامها) — قاعدة واحدة للتفاصيل والقائمة.
        /// access = StudyKit.PlanAccessAsync (من يدير مراحل العمل ومراحل الجودة)، والخطوة من dto.QualityPhase.
        /// </summary>
        public static void ApplyFlags(StudyProjectDto dto, Viewer viewer, StudyRules.PlanAccess access)
        {
            var status = (StudyProjectStatus)dto.Status;
            var open = status is StudyProjectStatus.Running or StudyProjectStatus.Suspended;
            var inScope = StudyRules.InScope(viewer, dto.BranchId);
            dto.CanEdit = inScope && viewer.Has(StudyPermissions.EditProject) && open;
            dto.CanDelete = inScope && viewer.Has("DeleteStudyProject") && status == StudyProjectStatus.Running
                            && dto.Stages.All(s => s.TasksTotal == 0);
            var canCancelDocuments = inScope && viewer.Has(StudyPermissions.CancelDocuments);
            dto.CanCancel = canCancelDocuments && open;
            // من يملك الإلغاء يعيد التفعيل، للمشروع الملغى الذي ما زال أصله معتمداً:
            // أمر البدء لمشروع المركزية، والطلب لمشروع الفرع الجغرافي (بلا أمر بدء)
            var originApproved = dto.StartOrderId != null || dto.Track != (int)StudyTrack.Coordination
                ? dto.StartOrderStatus == (int)StudyDocumentStatus.Approved
                : dto.RequestStatus == (int)StudyDocumentStatus.Approved;
            dto.CanReactivate = canCancelDocuments && status == StudyProjectStatus.Cancelled && originApproved;
            var phase = (StudyQualityPhase)dto.QualityPhase;
            var running = inScope && status == StudyProjectStatus.Running;
            // الجدول الزمني لتنفيذ المشروع: الرفع هنا (التسليم المعلّق يُطفئه في التفاصيل)، والرؤية والتأكيد في DetailAsync.
            // بعده الطباعة والأرشفة (صفحتها: StudyArchiveRules) ثم تأكيد التسليم (الديوان أو التنسيق والارتباط، 2026-12-10)
            var scheduleApproved = dto.ScheduleApprovedAt != null;
            dto.CanUploadSchedule = StudyScheduleRules.CanUpload(viewer, dto.BranchId, status, phase, false, scheduleApproved);
            // قرار موقّعي المخطط يُحسب من سطوره في التفاصيل (DetailAsync)
            dto.CanApproveSchedule = dto.CanReturnSchedule = false;
            dto.CanConfirmHandover = StudyArchiveRules.CanConfirmHandover(viewer, dto.BranchId, status, phase);
            // إعادة فتح المشروع المسلَّم كإصدار جديد، وتعديل تاريخ نهايته بسبب (2026-12-20)
            dto.CanReopen = inScope && viewer.Has(StudyPermissions.ReopenProject) && status == StudyProjectStatus.Completed;
            dto.CanChangeEndDate = StudyEndDateRules.CanChangeProject(viewer, dto.BranchId, status, access);

            // خطوة ضبط الجودة الإلزامية: إحالة من يدير مراحل العمل، واعتماد قسم الجودة أو إعادته
            // القاعدة نفسها في StudyRules.ReferProblem: مرحلة عمل واحدة على الأقل في الإصدار الحالي، وكل مراحل العمل مغلقة
            var workStages = dto.Stages.Where(s => !s.IsQualityControl && s.LinkedDocument == (int)StudyLinkedDocument.None
                                                   && s.ProjectVersion == dto.Version).ToList();
            var qualityStages = dto.Stages.Where(s => s.IsQualityControl).ToList();
            dto.CanReferToQuality = running && phase == StudyQualityPhase.Execution && access.Work && viewer.Has(StudyPermissions.EditProject)
                && workStages.Count > 0 && dto.Stages.Where(s => !s.IsQualityControl).All(s => s.Status == (int)StudyStageStatus.Closed);
            // بعد اعتمادها وقبل توقيع رئيس الفرع لا قرار للجودة (2026-12-12): يقرّر رئيس الفرع (أعلامه في التفاصيل)
            var qualityDecider = running && phase == StudyQualityPhase.QualityControl && dto.QualityApprovedAt == null && access.Quality
                && viewer.Has(StudyPermissions.SignAsQualityControl);
            dto.CanReturnFromQuality = qualityDecider;
            // المرحلة الإلزامية مغلقة = تقريرها مرفوع (مهمتها تكتمل بالرفع، وإغلاقها يتحقق منه)
            dto.CanApproveQuality = qualityDecider && qualityStages.Any(s => s.IsQualityReport)
                && qualityStages.All(s => s.Status == (int)StudyStageStatus.Closed);

            // مراحل الخطوة الحالية: العمل بقاعدة المسار، والجودة لقسمها، وبعد اعتماد الجودة لا شيء (ولا وهو بانتظار رئيس الفرع)
            phase = StudyRules.StagePhase(phase, dto.QualityApprovedAt);
            var plan = StudyRules.NewStageIsQuality(phase) is bool current && open && inScope
                && StudyRules.CanManageStage(access, phase, current);
            dto.CanAddStage = plan && viewer.Has("CreateStudyStage");
            dto.CanEditStages = plan && viewer.Has("EditStudyStage");
            dto.CanDeleteStages = plan && viewer.Has("DeleteStudyStage");
            dto.CanCloseStages = plan && viewer.Has("CloseStudyStage");
            // إضافة مهمة: القسم المسؤول عن المرحلة فقط، ومرحلة الخطوة الحالية — القاعدة نفسها في StudyStageSupport.StageDto
            foreach (var s in dto.Stages)
            {
                s.CanAddTask = open && inScope && StudyRules.CanManageStage(access, phase, s.IsQualityControl)
                               && s.Status != (int)StudyStageStatus.Closed && viewer.Has("CreateStudyTask")
                               && StudyRules.CanManageStageTasks(viewer, s.ResponsibleDepartmentId);
                // القاعدة نفسها في StudyEndDateRules.CanChangeStage (StudyStageSupport.StageDto)
                s.CanChangeEndDate = open && inScope && viewer.Has("EditStudyStage") && s.LinkedDocument == (int)StudyLinkedDocument.None
                                     && s.Status != (int)StudyStageStatus.Closed && StudyRules.CanManageStage(access, phase, s.IsQualityControl);
            }
        }

        public static bool IsOpen(StudyProject p) => p.Status is StudyProjectStatus.Running or StudyProjectStatus.Suspended;

        /// <summary>
        /// قرار ضبط الجودة (اعتماد أو إعادة): مشروع جارٍ عند ضبط الجودة، ومتخذه من قسم ضبط الجودة
        /// (صلاحية SignStudyAsQualityControl على المسار نفسه)؛ مدير النظام مستثنى
        /// </summary>
        public async Task<StudyProject> LoadQualityStepAsync(int id, Viewer viewer)
        {
            var project = await LoadAsync(id, viewer);
            if (project.Status != StudyProjectStatus.Running)
                throw new InvalidOperationException("المشروع غير جارٍ");
            if (project.QualityPhase != StudyQualityPhase.QualityControl)
                throw new InvalidOperationException("المشروع ليس عند ضبط الجودة");
            if (StudyRules.AwaitingBranchHeadQuality(project))
                throw new InvalidOperationException("اعتمد ضبط الجودة المشروع وهو بانتظار توقيع رئيس الفرع — يعود إلى الجودة إن أعاده");
            if (!(await _kit.PlanAccessAsync(viewer, project)).Quality)
                throw new UnauthorizedAccessException("يقرّر خطوة الجودة قسم ضبط الجودة وحده");
            return project;
        }

        /// <summary>
        /// إشعار من يدير مراحل العمل (حاملو EditStudyProject: في الفرع للمركزية، وفي القسم المختص — التنسيق والارتباط — للفرع الجغرافي)
        /// ومنسق المشروع
        /// </summary>
        public async Task NotifyPlanManagersAsync(StudyProject project, string title, string message)
        {
            var departmentId = StudyRules.TrackOf(project.Request) == StudyTrack.Coordination ? project.StartOrder?.CompetentDepartmentId : null;
            await _kit.NotifyHoldersAsync(StudyPermissions.EditProject, project.BranchId, departmentId, title, message,
                StudyEntityType.Project, project.Id, StudyRules.ManagerRecipients(project));
        }

        public async Task<StudyProject> LoadAsync(int id, Viewer viewer)
        {
            var entity = await _service.GetByIdAsync(id) ?? throw new KeyNotFoundException("المشروع غير موجود");
            StudyRules.EnsureInScope(viewer, entity.BranchId);
            return entity;
        }

        /// <summary>
        /// حدّ الرؤية على قائمة مشاريع (2026-11-10): العلمان CanViewFull/ViewLevel، ولغير الكامل تُخفى المراحل خارج حدّه
        /// (مراحل قسمه، وكل مرحلة فيها مهمة يراها). الأعلام تُحسب قبلاً من كل المراحل، والنسبة الكلية من كل المراحل كما هي.
        /// </summary>
        public async Task ApplyScopeAsync(IReadOnlyList<StudyProjectDto> dtos, Viewer viewer)
        {
            var restricted = new List<(StudyProjectDto Dto, ProjectScope Scope)>();
            foreach (var dto in dtos)
            {
                var scope = ProjectScope.For(viewer, dto.ManagerUserId);
                scope.Stamp(dto);
                if (!scope.IsFull) restricted.Add((dto, scope));
            }
            if (restricted.Count == 0) return;
            var withTasks = await _stages.GetStageIdsWithTasksAsync(restricted.Select(r => r.Dto.Id), restricted[0].Scope.TaskFilter()!);
            foreach (var (dto, scope) in restricted)
                dto.Stages = dto.Stages.Where(s => scope.CanSeeStage(s.ResponsibleDepartmentId, s.Id, withTasks)).ToList();
        }

        public async Task<StudyProjectDto> DetailAsync(int id, Viewer viewer)
        {
            var entity = await LoadAsync(id, viewer);
            var dto = await ToDtoAsync(entity, viewer);
            var scope = ProjectScope.For(viewer, entity);
            await ApplyScopeAsync([dto], viewer);
            // الفريق بإسقاط مباشر (بلا كيانات User) ثم أعلام إدارة أعضاء كل قسم؛ ولغير الكامل صف قسمه بأعضاء حدّه فقط
            var teamLimit = scope.TeamLimit();
            dto.Departments = scope.IsFull ? await _service.GetTeamAsync(id) : teamLimit == null ? [] : await _service.GetTeamAsync(id, teamLimit);
            foreach (var d in dto.Departments)
                d.CanManageMembers = viewer.Has(StudyPermissions.AddProjectMember) && StudyRules.InDepartment(viewer, d.DepartmentId) && IsOpen(entity);
            var requestId = entity.RequestId;
            // مكاتب كل قسم مشارك (هدف «مكتب» في المهمة) — بلا ViewOffices
            var offices = await _service.GetOfficesOfDepartmentsAsync(dto.Departments.Select(d => d.DepartmentId));
            foreach (var d in dto.Departments)
                d.Offices = offices.Where(o => o.DepartmentId == d.DepartmentId).Select(o => new StudyOfficeOptionDto(o.Id, o.Name)).ToList();
            dto.Chain = await _kit.ChainAsync(requestId);
            dto.Approvals = await _kit.ApprovalsAsync(ApprovalOwner.Of(entity, requestId));
            // تسليم معلّق بالتواقيع القديمة (قبل 2026-12-10؛ الهجرة حذفت المعلّق منها — احتياط)
            var handoverPending = StudyScheduleRules.IsHandoverPending(dto.Approvals.Select(a => (StudyDecision)a.Decision));
            if (handoverPending) dto.CanReferToQuality = dto.CanUploadSchedule = dto.CanConfirmHandover = false;
            // الجدول الزمني لتنفيذ المشروع: ملفاه لمن يراه، والتأكيد في الخطوة 3 بعد رفع ملفي PDF وXML
            dto.CanViewSchedule = StudyScheduleRules.CanView(viewer, entity.BranchId, scope.IsFull);
            // تقارير ضبط الجودة بجولاتها: لصاحب الرؤية الكاملة ولقسم الجودة
            if (await _reports.CanViewAsync(viewer, entity)) dto.QualityReports = await _reports.AllAsync(entity);
            if (dto.CanViewSchedule || dto.CanUploadSchedule)
            {
                dto.ScheduleFiles = await _service.GetScheduleFilesAsync(id);
                dto.CanSubmitSchedule = StudyScheduleRules.CanSubmit(viewer, entity.BranchId, entity.Status, entity.QualityPhase,
                    StudyScheduleRules.HasBothFiles(dto.ScheduleFiles.Select(f => f.Kind)));
            }
            // تواقيع المخطط: يراها من يرى المخطط أو يوقّع أحد سطورها، والقرار لمن حان دوره (لا قرار مع تسليم معلّق)
            var scheduleApprovals = await _kit.ApprovalsAsync(ApprovalOwner.OfSchedule(entity));
            if (handoverPending) scheduleApprovals.ForEach(a => a.CanDecide = false);
            dto.CanApproveSchedule = dto.CanReturnSchedule = scheduleApprovals.Any(a => a.CanDecide);
            if (dto.CanViewSchedule || dto.CanApproveSchedule) dto.ScheduleApprovals = scheduleApprovals;
            // اعتماد ضبط الجودة (ضبط الجودة ثم رئيس الفرع، 2026-12-12): القرار لمن حان دوره، والسطور لصاحب الرؤية الكاملة ولقسم الجودة ولموقّعيها
            var qualityApprovals = await _kit.ApprovalsAsync(ApprovalOwner.OfQuality(entity));
            dto.CanApproveQualityAsBranchHead = dto.CanReturnQualityAsBranchHead = qualityApprovals.Any(a => a.CanDecide);
            if (scope.IsFull || dto.CanApproveQualityAsBranchHead || qualityApprovals.Any(a => a.SignerUserId == viewer.Id)
                || (await _kit.PlanAccessAsync(viewer, entity)).Quality)
                dto.QualityApprovals = qualityApprovals;
            // إصدارات إعادة الفتح للجميع ممن يرى المشروع، وتعديلات تواريخ النهاية لصاحب الرؤية الكاملة
            dto.VersionHistory = await _service.GetRevisionsAsync(id);
            if (scope.IsFull) dto.EndDateHistory = await _service.GetEndDateChangesAsync(id);
            // تواقيع التسليم لمن وقّع سطراً منها أو يملك صلاحية توقيع سطر منها (أو الرؤية الكاملة)
            if (!scope.CanSeeApprovals(viewer, dto.Approvals)) dto.Approvals = [];
            return dto;
        }

        public static void EnsureOpen(StudyProject p)
        {
            if (!IsOpen(p)) throw new InvalidOperationException("المشروع مكتمل أو ملغى — لا يُعدَّل");
        }
    }
}
