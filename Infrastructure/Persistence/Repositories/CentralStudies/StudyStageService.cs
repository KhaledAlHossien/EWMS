using System.Linq.Expressions;
using Application.Interfaces.CentralStudies;
using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.CentralStudies
{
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
