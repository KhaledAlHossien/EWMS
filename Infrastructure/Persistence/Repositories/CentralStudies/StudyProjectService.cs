using System.Linq.Expressions;
using Application.DTOs.Request;
using Application.DTOs.Response;
using Application.Interfaces;
using Application.Features.CentralStudies;
using Domain.Entities;
using Domain.Entities.CentralStudiesBranch;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories
{
    public class StudyProjectService : StudyRepositoryBase, IStudyProjectService
    {
        public StudyProjectService(DataContext context) : base(context) { }

        // الفريق (الأقسام والأعضاء) لا يُحمَّل هنا: تحميل كيان User كاملاً لكل عضو يجعل الاستعلام المقسَّم يرتّب صفوفاً عريضة
        // ويطلب ذاكرة تنفيذ كبيرة (8.9 MB لـ 200 عضو) — انظر GetTeamAsync
        private IQueryable<StudyProject> WithDetails() =>
            _context.StudyProjects
                .Include(p => p.Request).ThenInclude(r => r.StudyBranch)
                .Include(p => p.StartOrder)
                .Include(p => p.Branch)
                .Include(p => p.Manager)
                .Include(p => p.QualityApprovedBy)
                .Include(p => p.ScheduleSubmittedBy)
                .Include(p => p.ScheduleApprovedBy)
                .Include(p => p.ArchivedBy)
                .Include(p => p.HandedOverBy)
                .Include(p => p.CreatedBy)
                .Include(p => p.Stages).ThenInclude(s => s.ResponsibleDepartment)
                .Include(p => p.Stages).ThenInclude(s => s.ClosedBy)
                .Include(p => p.Stages).ThenInclude(s => s.Tasks)
                .AsSplitQuery();

        public async Task<StudyProject?> GetByIdAsync(int id) =>
            await WithDetails().FirstOrDefaultAsync(p => p.Id == id);

        /// <summary>
        /// الأقسام المشاركة وأعضاء فريقها كإسقاط مباشر إلى DTO: الاسم فقط من المستخدم (العضو ومن عيّنه ومن أضاف القسم)
        /// بلا تحميل كيان User ولا تتبّع — الواجهة لا تحتاج غير الأسماء. استعلامان مسطَّحان بلا ORDER BY في SQL
        /// (الترتيب والتجميع في الذاكرة): ترتيب صفوف عريضة (أسماء nvarchar(max)) هو ما كان يطلب ذاكرة تنفيذ كبيرة.
        /// </summary>
        public async Task<List<ProjectDepartmentDto>> GetTeamAsync(int projectId, TeamLimit? limit = null)
        {
            var departmentsQuery = _context.ProjectDepartments.AsNoTracking().Where(d => d.ProjectId == projectId);
            if (limit != null) departmentsQuery = departmentsQuery.Where(d => d.DepartmentId == limit.DepartmentId);
            var departments = await departmentsQuery
                .Select(d => new ProjectDepartmentDto
                {
                    Id = d.Id,
                    DepartmentId = d.DepartmentId,
                    DepartmentName = d.Department.Name,
                    AddedByName = d.AddedBy.FullName,
                    AddedAt = d.AddedAt
                })
                .ToListAsync();

            var membersQuery = _context.ProjectMembers.AsNoTracking().Where(m => m.ProjectDepartment.ProjectId == projectId);
            if (limit != null)
            {
                membersQuery = membersQuery.Where(m => m.ProjectDepartment.DepartmentId == limit.DepartmentId);
                if (limit.OnlyUserId is int onlyUser) membersQuery = membersQuery.Where(m => m.UserId == onlyUser);
                else if (limit.OfficeId is int officeId) membersQuery = membersQuery.Where(m => m.User.OfficeId == officeId);
            }
            var members = await membersQuery
                .Select(m => new
                {
                    m.ProjectDepartmentId,
                    Member = new ProjectMemberDto
                    {
                        UserId = m.UserId,
                        FullName = m.User.FullName,
                        RoleTitle = m.RoleTitle,
                        AssignedByName = m.AssignedBy.FullName,
                        AssignedAt = m.AssignedAt
                    }
                })
                .ToListAsync();

            var byDepartment = members.ToLookup(x => x.ProjectDepartmentId, x => x.Member);
            foreach (var d in departments)
                d.Members = byDepartment[d.Id].OrderBy(m => m.AssignedAt).ThenBy(m => m.UserId).ToList();
            return departments.OrderBy(d => d.AddedAt).ThenBy(d => d.Id).ToList();
        }

        public async Task<(List<StudyProjectDto> Items, int Total)> SearchAsync(
            StudyDocumentFilterDto filter, int? branchLimit, int page, int pageSize)
        {
            var query = _context.StudyProjects.AsQueryable();
            if (branchLimit != null) query = query.Where(p => p.BranchId == branchLimit);
            if (filter.BranchId is int branchId) query = query.Where(p => p.BranchId == branchId);
            // يخدمه الفهرس (BranchId, SiteId)؛ حدّ فرع المستخدم أعلاه يبقى مطبَّقاً فلا يرى أحد مشاريع موقع خارج فرعه
            if (filter.SiteId is int siteId) query = query.Where(p => p.SiteId == siteId);
            if (filter.StudyBranchId is int studyBranchId) query = query.Where(p => p.Request.StudyBranchId == studyBranchId);
            if (filter.QualityPhase is int qualityPhase) query = query.Where(p => (int)p.QualityPhase == qualityPhase);
            if (filter.Status is int status) query = query.Where(p => (int)p.Status == status);
            if (filter.From is DateTime from) query = query.Where(p => p.PlannedStartDate >= from.Date);
            if (filter.To is DateTime to) query = query.Where(p => p.PlannedStartDate <= to.Date);
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var text = filter.Search.Trim();
                query = query.Where(p => p.Code.Contains(text) || p.Name.Contains(text));
            }

            var total = await query.CountAsync();
            var ids = await query.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
                .Skip((page - 1) * pageSize).Take(pageSize).Select(p => p.Id).ToListAsync();
            if (ids.Count == 0) return ([], total);

            // ثلاثة استعلامات مسطّحة بلا ORDER BY (التجميع والترتيب في الذاكرة): المشاريع، مراحلها، وأرقام مهامها فقط
            var projects = await _context.StudyProjects.AsNoTracking().Where(p => ids.Contains(p.Id))
                .Select(p => new StudyProjectDto
                {
                    Id = p.Id,
                    Code = p.Code,
                    Name = p.Name,
                    RequestId = p.RequestId,
                    RequestNumber = p.Request.RequestNumber,
                    RequestStatus = (int)p.Request.Status,
                    StartOrderId = p.StartOrderId,
                    StartOrderNumber = p.StartOrder == null ? null : p.StartOrder.OrderNumber,
                    BranchId = p.BranchId,
                    BranchName = p.Branch.Name,
                    StudyBranchId = p.Request.StudyBranchId,
                    StudyBranchCode = p.Request.StudyBranch.Code,
                    StudyBranchName = p.Request.StudyBranch.Name,
                    Track = (int)p.Request.StudyBranch.Track,
                    SiteId = p.SiteId,
                    ManagerUserId = p.ManagerUserId,
                    ManagerName = p.Manager.FullName,
                    ExternalManagerName = p.ExternalManagerName,
                    ExternalManagerParty = p.ExternalManagerParty,
                    PlannedStartDate = p.PlannedStartDate,
                    PlannedEndDate = p.PlannedEndDate,
                    ActualStartDate = p.ActualStartDate,
                    ActualEndDate = p.ActualEndDate,
                    Status = (int)p.Status,
                    QualityPhase = (int)p.QualityPhase,
                    QualityReferredAt = p.QualityReferredAt,
                    QualityReturnedAt = p.QualityReturnedAt,
                    QualityReturnReason = p.QualityReturnReason,
                    QualityApprovedAt = p.QualityApprovedAt,
                    QualityApprovedByName = p.QualityApprovedBy == null ? null : p.QualityApprovedBy.FullName,
                    QualityBranchHeadApprovedAt = p.QualityBranchHeadApprovedAt,
                    QualityBranchHeadReturnedAt = p.QualityBranchHeadReturnedAt,
                    QualityBranchHeadReturnReason = p.QualityBranchHeadReturnReason,
                    ScheduleSubmittedAt = p.ScheduleSubmittedAt,
                    ScheduleSubmittedByName = p.ScheduleSubmittedBy == null ? null : p.ScheduleSubmittedBy.FullName,
                    ScheduleApprovedAt = p.ScheduleApprovedAt,
                    ScheduleApprovedByName = p.ScheduleApprovedBy == null ? null : p.ScheduleApprovedBy.FullName,
                    ScheduleReturnedAt = p.ScheduleReturnedAt,
                    ScheduleReturnReason = p.ScheduleReturnReason,
                    ArchivedAt = p.ArchivedAt,
                    ArchivedByName = p.ArchivedBy == null ? null : p.ArchivedBy.FullName,
                    HandedOverAt = p.HandedOverAt,
                    HandedOverByName = p.HandedOverBy == null ? null : p.HandedOverBy.FullName,
                    StartOrderStatus = p.StartOrder == null ? 0 : (int)p.StartOrder.Status,
                    CreatedByName = p.CreatedBy.FullName,
                    CreatedAt = p.CreatedAt,
                    UpdatedAt = p.UpdatedAt,
                    RowVersion = p.RowVersion
                })
                .ToListAsync();

            var stages = await _context.ProjectStages.AsNoTracking().Where(s => ids.Contains(s.ProjectId))
                .Select(s => new ProjectStageDto
                {
                    Id = s.Id,
                    ProjectId = s.ProjectId,
                    Name = s.Name,
                    LinkedDocument = (int)s.LinkedDocument,
                    IsQualityControl = s.IsQualityControl,
                    IsQualityReport = s.IsQualityReport,
                    SortOrder = s.SortOrder,
                    Weight = s.Weight,
                    PlannedStartDate = s.PlannedStartDate,
                    PlannedEndDate = s.PlannedEndDate,
                    ActualStartDate = s.ActualStartDate,
                    ActualEndDate = s.ActualEndDate,
                    Status = (int)s.Status,
                    ResponsibleDepartmentId = s.ResponsibleDepartmentId,
                    ResponsibleDepartmentName = s.ResponsibleDepartment == null ? null : s.ResponsibleDepartment.Name,
                    ClosedByName = s.ClosedBy == null ? null : s.ClosedBy.FullName,
                    ClosedAt = s.ClosedAt,
                    RowVersion = s.RowVersion
                })
                .ToListAsync();

            var tasks = await _context.StageTasks.AsNoTracking().Where(t => ids.Contains(t.Stage.ProjectId))
                .Select(t => new { t.StageId, t.Progress, t.Weight, t.Status })
                .ToListAsync();
            var tasksByStage = tasks.ToLookup(t => t.StageId);
            var stagesByProject = stages.ToLookup(s => s.ProjectId);

            // نسب التقدم بقاعدة StudyRules نفسها (المرحلة المغلقة = 100، والباقي متوسط موزون لمهامها)
            foreach (var stage in stages)
            {
                var stageTasks = tasksByStage[stage.Id].ToList();
                stage.TasksTotal = stageTasks.Count;
                stage.TasksDone = stageTasks.Count(t => t.Status == StudyTaskStatus.Done);
                stage.StatusName = StudyRules.Name((StudyStageStatus)stage.Status);
                stage.LinkedDocumentName = StudyRules.Name((StudyLinkedDocument)stage.LinkedDocument);
                stage.Progress = (StudyStageStatus)stage.Status == StudyStageStatus.Closed
                    ? 100
                    : StudyRules.Weighted(stageTasks.Select(t => (t.Progress, t.Weight)));
            }
            foreach (var project in projects)
            {
                project.Stages = stagesByProject[project.Id].OrderBy(s => s.SortOrder).ThenBy(s => s.Id).ToList();
                project.StatusName = StudyRules.Name((StudyProjectStatus)project.Status);
                project.QualityPhaseName = StudyRules.Name((StudyQualityPhase)project.QualityPhase, project.ScheduleApprovedAt != null, project.QualityApprovedAt != null);
                project.TrackName = StudyRules.Name((StudyTrack)project.Track);
                // مراحل العمل وحدها (StudyRules.ProjectProgress)
                project.Progress = StudyRules.Weighted(project.Stages
                    .Where(s => s.LinkedDocument == (int)StudyLinkedDocument.None).Select(s => (s.Progress, s.Weight)));
            }
            return (projects.OrderBy(p => ids.IndexOf(p.Id)).ToList(), total);
        }

        public async Task<bool> ExistsForStartOrderAsync(int startOrderId) =>
            await _context.StudyProjects.AnyAsync(p => p.StartOrderId == startOrderId);

        public async Task<bool> ExistsForRequestAsync(int requestId) =>
            await _context.StudyProjects.AnyAsync(p => p.RequestId == requestId);

        public async Task<bool> CodeExistsAsync(string code, int? excludeId = null) =>
            await _context.StudyProjects.AnyAsync(p => p.Code == code && p.Id != excludeId);

        public async Task<bool> HasContentAsync(int projectId) =>
            await _context.StageTasks.AnyAsync(t => t.Stage.ProjectId == projectId)
            || await _context.ProjectDrawings.AnyAsync(d => d.ProjectId == projectId)
            || await _context.StudyAttachments.AnyAsync(a => a.ProjectId == projectId)
            || await _context.StudyScheduleFiles.AnyAsync(f => f.ProjectId == projectId)
            || await _context.StudyQualityReports.AnyAsync(f => f.ProjectId == projectId);

        public async Task<List<StudyScheduleFileDto>> GetScheduleFilesAsync(int projectId) =>
            (await _context.StudyScheduleFiles.AsNoTracking().Where(f => f.ProjectId == projectId)
                .Select(f => new StudyScheduleFileDto
                {
                    Id = f.Id,
                    Kind = (int)f.Kind,
                    FileName = f.FileName,
                    ContentType = f.ContentType,
                    Size = f.Size,
                    UploadedByName = f.UploadedBy.FullName,
                    UploadedAt = f.UploadedAt
                })
                .ToListAsync())
            .Select(f => { f.KindName = StudyRules.Name((StudyScheduleFileKind)f.Kind); return f; })
            .OrderBy(f => f.Kind)
            .ToList();

        public async Task<StudyScheduleFile?> GetScheduleFileAsync(int projectId, StudyScheduleFileKind kind) =>
            await _context.StudyScheduleFiles.FirstOrDefaultAsync(f => f.ProjectId == projectId && f.Kind == kind);

        public async Task SaveScheduleFileAsync(StudyScheduleFile file)
        {
            if (file.Id == 0) _context.StudyScheduleFiles.Add(file);
            await SaveChangesAsync();
        }

        public async Task<List<StudyQualityReportDto>> GetQualityReportsAsync(int projectId) =>
            (await _context.StudyQualityReports.AsNoTracking().Where(r => r.ProjectId == projectId)
                .Select(r => new StudyQualityReportDto
                {
                    Id = r.Id,
                    ReferredAt = r.ReferredAt,
                    FileName = r.FileName,
                    ContentType = r.ContentType,
                    Size = r.Size,
                    UploadedByName = r.UploadedBy.FullName,
                    UploadedAt = r.UploadedAt
                })
                .ToListAsync())
            .OrderByDescending(r => r.ReferredAt)
            .ToList();

        public async Task<StudyQualityReport?> GetQualityReportAsync(int projectId, DateTime referredAt) =>
            await _context.StudyQualityReports.Include(r => r.UploadedBy)
                .FirstOrDefaultAsync(r => r.ProjectId == projectId && r.ReferredAt == referredAt);

        public async Task<StudyQualityReport?> GetQualityReportByIdAsync(int id) =>
            await _context.StudyQualityReports.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);

        public async Task SaveQualityReportAsync(StudyQualityReport report)
        {
            if (report.Id == 0) _context.StudyQualityReports.Add(report);
            await SaveChangesAsync();
        }

        public async Task<int> GetRequestIdAsync(int projectId) =>
            await _context.StudyProjects.Where(p => p.Id == projectId)
                .Select(p => p.RequestId).FirstOrDefaultAsync();

        public async Task<StudyTrack> GetTrackAsync(int projectId) =>
            await _context.StudyProjects.Where(p => p.Id == projectId)
                .Select(p => p.Request.StudyBranch.Track).FirstOrDefaultAsync();

        public async Task<(StudyTrack Track, string Name)> GetStudyBranchAsync(int projectId)
        {
            var branch = await _context.StudyProjects.Where(p => p.Id == projectId)
                .Select(p => new { p.Request.StudyBranch.Track, p.Request.StudyBranch.Name }).FirstOrDefaultAsync()
                ?? throw new KeyNotFoundException("المشروع غير موجود");
            return (branch.Track, branch.Name);
        }

        public async Task<StudyProject> AddAsync(StudyProject project)
        {
            _context.StudyProjects.Add(project);
            await SaveChangesAsync();
            return project;
        }

        public async Task UpdateAsync(StudyProject project, byte[]? expectedRowVersion = null)
        {
            ExpectVersion(project, expectedRowVersion);
            await SaveChangesAsync();
        }

        public async Task ReactivateAsync(StudyProject project, StudyActivityLog activity, IReadOnlyCollection<Notification> notifications, CancellationToken ct)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(ct);
            // مشروع المركزية يتبع أمر بدئه، ومشروع الفرع الجغرافي (بلا أمر بدء) يتبع طلبه
            if (project.StartOrderId is int startOrderId)
            {
                if (await LockStartOrderStatusAsync(startOrderId, ct) != StudyDocumentStatus.Approved)
                    throw new InvalidOperationException("إعادة تفعيل المشروع تتطلب أمر بدء معتمداً");
            }
            else if (await LockRequestStatusAsync(project.RequestId, ct) != StudyDocumentStatus.Approved)
                throw new InvalidOperationException("إعادة تفعيل المشروع تتطلب طلب دراسة غير ملغى");

            project.Status = StudyProjectStatus.Running;
            project.UpdatedAt = DateTime.Now;
            _context.StudyActivityLogs.Add(activity);
            _context.Notifications.AddRange(notifications);
            await SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }

        public async Task<(List<int> AssigneeIds, List<int> DepartmentIds)> GetOpenTaskRecipientsAsync(int projectId, CancellationToken ct)
        {
            var openTasks = _context.StageTasks.Where(t => t.Stage.ProjectId == projectId
                && t.Stage.Status != StudyStageStatus.Closed && t.Status != StudyTaskStatus.Done);

            var assignees = await openTasks.Where(t => t.TargetType == StudyTaskTarget.User && t.Assignee != null
                    && t.Assignee.IsActive && t.Assignee.BranchId == t.Stage.Project.BranchId)
                .Select(t => t.AssigneeUserId!.Value).Distinct().ToListAsync(ct);

            var departments = await _context.ProjectDepartments.Where(d => d.ProjectId == projectId
                    && openTasks.Any(t => (t.TargetType == StudyTaskTarget.Department && t.DepartmentId == d.DepartmentId)
                        || (t.TargetType == StudyTaskTarget.Office && t.Office != null && t.Office.DepartmentId == d.DepartmentId)))
                .Select(d => d.DepartmentId).ToListAsync(ct);

            return (assignees, departments);
        }

        public async Task DeleteAsync(StudyProject project)
        {
            // تواقيع مخطط التنفيذ الزمني واعتماد ضبط الجودة بلا حذف متسلسل في القاعدة (مساران آخران إلى StudyApprovals بعد تسليم المشروع)
            _context.StudyApprovals.RemoveRange(_context.StudyApprovals.Where(a => a.ScheduleProjectId == project.Id || a.QualityProjectId == project.Id));
            _context.StudyProjects.Remove(project);
            await SaveChangesAsync();
        }

        // ----- الأقسام المشاركة والفريق -----
        public async Task<ProjectDepartment?> GetProjectDepartmentAsync(int id) =>
            await _context.ProjectDepartments
                .Include(d => d.Project)
                .Include(d => d.Department)
                .Include(d => d.Members)
                .FirstOrDefaultAsync(d => d.Id == id);

        public async Task<bool> DepartmentParticipatesAsync(int projectId, int departmentId) =>
            await _context.ProjectDepartments.AnyAsync(d => d.ProjectId == projectId && d.DepartmentId == departmentId);

        public async Task<bool> HasTasksForDepartmentAsync(int projectId, int departmentId) =>
            await _context.StageTasks.AnyAsync(t => t.Stage.ProjectId == projectId
                && (t.DepartmentId == departmentId || (t.Office != null && t.Office.DepartmentId == departmentId)));

        public async Task<bool> IsMemberAsync(int projectId, int userId) =>
            await _context.ProjectMembers.AnyAsync(m => m.ProjectDepartment.ProjectId == projectId && m.UserId == userId);

        public async Task<bool> IsMemberOfDepartmentAsync(int projectId, int userId, int departmentId) =>
            await _context.ProjectMembers.AnyAsync(m => m.ProjectDepartment.ProjectId == projectId && m.UserId == userId
                && m.User.DepartmentId == departmentId);

        public async Task<(int Id, int ManagerUserId)?> GetBriefByRequestAsync(int requestId)
        {
            var row = await _context.StudyProjects.AsNoTracking()
                .Where(p => p.RequestId == requestId)
                .Select(p => new { p.Id, p.ManagerUserId }).FirstOrDefaultAsync();
            return row == null ? null : (row.Id, row.ManagerUserId);
        }

        public async Task<bool> HasTasksForUserAsync(int projectId, int userId) =>
            await _context.StageTasks.AnyAsync(t => t.Stage.ProjectId == projectId && t.AssigneeUserId == userId);

        public async Task<List<Domain.Entities.Office>> GetOfficesOfDepartmentsAsync(IEnumerable<int> departmentIds)
        {
            var ids = departmentIds.Distinct().ToList();
            if (ids.Count == 0) return [];
            return await _context.Offices.Where(o => ids.Contains(o.DepartmentId))
                .OrderBy(o => o.Name).ThenBy(o => o.Id).AsNoTracking().ToListAsync();
        }

        public async Task AddProjectDepartmentAsync(ProjectDepartment projectDepartment)
        {
            _context.ProjectDepartments.Add(projectDepartment);
            await SaveChangesAsync();
        }

        public async Task RemoveProjectDepartmentAsync(ProjectDepartment projectDepartment)
        {
            _context.ProjectDepartments.Remove(projectDepartment);
            await SaveChangesAsync();
        }

        public async Task AddMemberAsync(ProjectMember member)
        {
            _context.ProjectMembers.Add(member);
            await SaveChangesAsync();
        }

        public async Task RemoveMemberAsync(ProjectMember member)
        {
            _context.ProjectMembers.Remove(member);
            await SaveChangesAsync();
        }

        public Task SaveAsync() => SaveChangesAsync();
    }

    public class StudyStageService : StudyRepositoryBase, IStudyStageService
    {
        public StudyStageService(DataContext context) : base(context) { }

        public async Task<ProjectStage?> GetStageAsync(int id) =>
            await _context.ProjectStages
                .Include(s => s.Project).ThenInclude(p => p.Request).ThenInclude(r => r.StudyBranch)
                .Include(s => s.Project).ThenInclude(p => p.StartOrder)
                .Include(s => s.ResponsibleDepartment)
                .Include(s => s.ClosedBy)
                .Include(s => s.Tasks)
                .AsSplitQuery()
                .FirstOrDefaultAsync(s => s.Id == id);

        public async Task<List<ProjectStage>> GetStagesAsync(int projectId) =>
            await _context.ProjectStages.Where(s => s.ProjectId == projectId)
                .Include(s => s.ResponsibleDepartment)
                .Include(s => s.ClosedBy)
                .Include(s => s.Tasks)
                .AsSplitQuery()
                .OrderBy(s => s.SortOrder).ThenBy(s => s.Id)
                .ToListAsync();

        public async Task AddStageAsync(ProjectStage stage)
        {
            _context.ProjectStages.Add(stage);
            await SaveChangesAsync();
        }

        public async Task UpdateStageAsync(ProjectStage stage, byte[]? expectedRowVersion = null)
        {
            ExpectVersion(stage, expectedRowVersion);
            await SaveChangesAsync();
        }

        public async Task DeleteStageAsync(ProjectStage stage)
        {
            _context.ProjectStages.Remove(stage);
            await SaveChangesAsync();
        }

        private IQueryable<StageTask> TasksWithDetails() => _context.StageTasks
            .Include(t => t.Stage).ThenInclude(s => s.Project)
            .Include(t => t.Department)
            .Include(t => t.Office)
            .Include(t => t.Assignee)
            .Include(t => t.AssignedBy);

        public async Task<StageTask?> GetTaskAsync(int id) =>
            await TasksWithDetails().FirstOrDefaultAsync(t => t.Id == id);

        public async Task<List<StageTask>> GetTasksAsync(int stageId, Expression<Func<StageTask, bool>>? filter = null)
        {
            var query = TasksWithDetails().Where(t => t.StageId == stageId);
            if (filter != null) query = query.Where(filter);
            return await query.OrderBy(t => t.Status).ThenBy(t => t.PlannedEndDate).ThenBy(t => t.Id)
                .AsNoTracking().ToListAsync();
        }

        public async Task<HashSet<int>> GetStageIdsWithTasksAsync(IEnumerable<int> projectIds, Expression<Func<StageTask, bool>> filter)
        {
            var ids = projectIds.Distinct().ToList();
            if (ids.Count == 0) return [];
            var stageIds = await _context.StageTasks.AsNoTracking().Where(t => ids.Contains(t.Stage.ProjectId))
                .Where(filter).Select(t => t.StageId).Distinct().ToListAsync();
            return stageIds.ToHashSet();
        }

        public async Task<bool> IsTaskVisibleAsync(int taskId, Expression<Func<StageTask, bool>> filter) =>
            await _context.StageTasks.Where(t => t.Id == taskId).Where(filter).AnyAsync();

        // المهام بلا بدء مخطط في آخر مرحلتها
        public async Task<(List<StageTask> Items, int Total)> GetProjectTasksAsync(int projectId, int limit, Expression<Func<StageTask, bool>>? filter = null)
        {
            var scoped = _context.StageTasks.Where(t => t.Stage.ProjectId == projectId);
            var detailed = TasksWithDetails().Where(t => t.Stage.ProjectId == projectId);
            if (filter != null)
            {
                scoped = scoped.Where(filter);
                detailed = detailed.Where(filter);
            }
            var total = await scoped.CountAsync();
            var items = await detailed
                .OrderBy(t => t.Stage.SortOrder).ThenBy(t => t.StageId)
                .ThenBy(t => t.PlannedStartDate == null).ThenBy(t => t.PlannedStartDate).ThenBy(t => t.Id)
                .Take(limit)
                .AsNoTracking().ToListAsync();
            return (items, total);
        }

        public async Task<(List<StageTask> Items, int Total)> GetAssignedAsync(
            int userId, int? officeId, int? departmentId, bool openOnly, int page, int pageSize)
        {
            var query = _context.StageTasks.Where(t =>
                t.AssigneeUserId == userId
                || (officeId != null && t.OfficeId == officeId)
                || (departmentId != null && t.TargetType == StudyTaskTarget.Department && t.DepartmentId == departmentId));   // مهمة القسم لكل موظفيه
            if (openOnly) query = query.Where(t => t.Status != StudyTaskStatus.Done);
            query = query.Where(t => t.Stage.Project.Status != StudyProjectStatus.Cancelled);

            var total = await query.CountAsync();
            var ids = await query.OrderBy(t => t.Status).ThenBy(t => t.PlannedEndDate).ThenByDescending(t => t.Id)
                .Skip((page - 1) * pageSize).Take(pageSize).Select(t => t.Id).ToListAsync();
            var items = await TasksWithDetails().Where(t => ids.Contains(t.Id)).AsNoTracking().ToListAsync();
            return (items.OrderBy(t => ids.IndexOf(t.Id)).ToList(), total);
        }

        public async Task AddTaskAsync(StageTask task)
        {
            _context.StageTasks.Add(task);
            await SaveChangesAsync();
        }

        public async Task UpdateTaskAsync(StageTask task, byte[]? expectedRowVersion = null)
        {
            ExpectVersion(task, expectedRowVersion);
            await SaveChangesAsync();
        }

        public async Task DeleteTaskAsync(StageTask task)
        {
            _context.StageTasks.Remove(task);
            await SaveChangesAsync();
        }

        public Task SaveAsync() => SaveChangesAsync();
    }
}
