using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using Application.Features.CentralStudies;
using Application.Interfaces.CentralStudies;
using Domain.Entities.CentralStudiesBranch;
using Domain.Entities.Notifications;
using Domain.Enums.CentralStudiesBranch;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.CentralStudies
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
                    ManagerName = p.Manager != null ? p.Manager.FullName : p.ExternalManagerName ?? string.Empty,
                    ExternalManagerName = p.ExternalManagerName,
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
                    Version = p.Version,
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
                    ProjectVersion = s.ProjectVersion,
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
                // مراحل العمل في الإصدار الحالي وحدها (StudyRules.ProjectProgress)
                project.Progress = StudyRules.Weighted(project.Stages
                    .Where(s => s.LinkedDocument == (int)StudyLinkedDocument.None && s.ProjectVersion == project.Version).Select(s => (s.Progress, s.Weight)));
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

        public async Task<List<StudyProjectRevisionDto>> GetRevisionsAsync(int projectId) =>
            (await _context.StudyProjectRevisions.AsNoTracking().Where(r => r.ProjectId == projectId)
                .Select(r => new StudyProjectRevisionDto
                {
                    Version = r.Version,
                    Reason = r.Reason,
                    ReopenedByName = r.ReopenedBy.FullName,
                    ReopenedAt = r.ReopenedAt,
                    PreviousPlannedEndDate = r.PreviousPlannedEndDate,
                    PreviousActualEndDate = r.PreviousActualEndDate,
                    CompletedAt = r.CompletedAt
                }).ToListAsync())
            .OrderByDescending(r => r.Version)
            .Select(r => { r.VersionLabel = $"V{r.Version}"; return r; }).ToList();

        public void AddRevision(StudyProjectRevision revision) => _context.StudyProjectRevisions.Add(revision);

        public async Task CompleteRevisionAsync(int projectId, int version, DateTime at)
        {
            var revision = await _context.StudyProjectRevisions.FirstOrDefaultAsync(r => r.ProjectId == projectId && r.Version == version);
            if (revision != null) revision.CompletedAt ??= at;
        }

        public async Task<List<StudyEndDateChangeDto>> GetEndDateChangesAsync(int projectId) =>
            (await _context.StudyEndDateChanges.AsNoTracking().Where(c => c.ProjectId == projectId)
                .Select(c => new StudyEndDateChangeDto
                {
                    Id = c.Id,
                    EntityType = (int)c.EntityType,
                    EntityId = c.EntityId,
                    Title = c.Title,
                    OldEndDate = c.OldEndDate,
                    NewEndDate = c.NewEndDate,
                    Reason = c.Reason,
                    ChangedByName = c.ChangedBy.FullName,
                    ChangedAt = c.ChangedAt
                }).ToListAsync())
            .OrderByDescending(c => c.ChangedAt).ThenByDescending(c => c.Id)
            .Select(c => { c.EntityTypeName = StudyRules.Name((StudyEntityType)c.EntityType); return c; }).ToList();

        public void AddEndDateChange(StudyEndDateChange change) => _context.StudyEndDateChanges.Add(change);

        public async Task<List<StudyProjectReminderRow>> GetReminderRowsAsync()
        {
            var projects = await _context.StudyProjects.AsNoTracking().Where(p => p.Status == StudyProjectStatus.Running)
                .Select(p => new { p.Id, p.BranchId, p.Code, p.Name, p.ManagerUserId, p.PlannedEndDate, p.EndIn14NotifiedAt, p.EndIn3NotifiedAt, p.Progress80NotifiedAt })
                .ToListAsync();
            if (projects.Count == 0) return [];
            var ids = projects.Select(p => p.Id).ToList();
            var stages = await _context.ProjectStages.AsNoTracking()
                .Where(s => ids.Contains(s.ProjectId) && s.LinkedDocument == StudyLinkedDocument.None && s.ProjectVersion == s.Project.Version)
                .Select(s => new { s.Id, s.ProjectId, s.Status, s.Weight }).ToListAsync();
            var stageIds = stages.Select(s => s.Id).ToList();
            var tasks = (await _context.StageTasks.AsNoTracking().Where(t => stageIds.Contains(t.StageId))
                .Select(t => new { t.StageId, t.Progress, t.Weight }).ToListAsync()).ToLookup(t => t.StageId);
            // نسبة المشروع كـ StudyRules.ProjectProgress: مراحل العمل في الإصدار الحالي، المغلقة 100، وغيرها من مهامها الموزونة
            var progress = stages.GroupBy(s => s.ProjectId).ToDictionary(g => g.Key, g => StudyRules.Weighted(g.Select(s =>
                (s.Status == StudyStageStatus.Closed ? 100m : StudyRules.Weighted(tasks[s.Id].Select(t => (t.Progress, t.Weight))), s.Weight))));
            return projects.Select(p => new StudyProjectReminderRow(p.Id, p.BranchId, p.Code, p.Name, p.ManagerUserId, p.PlannedEndDate,
                progress.GetValueOrDefault(p.Id), p.EndIn14NotifiedAt, p.EndIn3NotifiedAt, p.Progress80NotifiedAt)).ToList();
        }

        public async Task MarkRemindersAsync(int projectId, DateTime? endIn14, DateTime? endIn3, DateTime? progress80)
        {
            var project = await _context.StudyProjects.FirstAsync(p => p.Id == projectId);
            if (endIn14 != null) project.EndIn14NotifiedAt = endIn14;
            if (endIn3 != null) project.EndIn3NotifiedAt = endIn3;
            if (progress80 != null) project.Progress80NotifiedAt = progress80;
            await _context.SaveChangesAsync();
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
            // تواقيع الجدول الزمني لتنفيذ المشروع واعتماد ضبط الجودة بلا حذف متسلسل في القاعدة (مساران آخران إلى StudyApprovals بعد تسليم المشروع)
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

        public async Task<(int Id, int? ManagerUserId)?> GetBriefByRequestAsync(int requestId)
        {
            var row = await _context.StudyProjects.AsNoTracking()
                .Where(p => p.RequestId == requestId)
                .Select(p => new { p.Id, p.ManagerUserId }).FirstOrDefaultAsync();
            return row == null ? null : (row.Id, row.ManagerUserId);
        }

        public async Task<bool> HasTasksForUserAsync(int projectId, int userId) =>
            await _context.StageTasks.AnyAsync(t => t.Stage.ProjectId == projectId && t.AssigneeUserId == userId);

        public async Task<List<Domain.Entities.Organization.Office>> GetOfficesOfDepartmentsAsync(IEnumerable<int> departmentIds)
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
}
