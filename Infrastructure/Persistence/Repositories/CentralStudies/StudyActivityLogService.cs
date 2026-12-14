using Application.Interfaces.CentralStudies;
using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.CentralStudies
{
    public class StudyActivityLogService : IStudyActivityLogService
    {
        private readonly DataContext _context;

        public StudyActivityLogService(DataContext context)
        {
            _context = context;
        }

        public async Task AddAsync(StudyActivityLog log)
        {
            _context.StudyActivityLogs.Add(log);
            await _context.SaveChangesAsync();
        }

        public async Task<(List<Application.DTOs.Response.CentralStudies.StudyActivityLogDto> Items, int Total)> GetForRequestAsync(
            int requestId, int page, int pageSize, int? projectId = null,
            System.Linq.Expressions.Expression<Func<StageTask, bool>>? visibleTasks = null)
        {
            var query = _context.StudyActivityLogs.AsNoTracking().Where(l => l.RequestId == requestId);
            if (visibleTasks != null && projectId is int project)
            {
                // سجل بحدّ الرؤية: تُخفى أحداث المشروع والمراحل والأقسام المشاركة والفريق، وتبقى مهام يراها فقط؛
                // ومرفقات المشروع تُخفى (الموجود منها بالمالك، والمحذوف بخاتمة عنوان السجل «… مشروع»). الوثائق والمخططات كما هي
                var visibleTaskIds = _context.StageTasks.Where(t => t.Stage.ProjectId == project).Where(visibleTasks).Select(t => t.Id);
                var projectAttachmentIds = _context.StudyAttachments.Where(a => a.ProjectId != null).Select(a => a.Id);
                var existingAttachmentIds = _context.StudyAttachments.Select(a => a.Id);
                var projectName = Application.Features.CentralStudies.StudyRules.Name(StudyEntityType.Project);
                query = query.Where(l =>
                    l.EntityType != StudyEntityType.Project && l.EntityType != StudyEntityType.Stage
                    && l.EntityType != StudyEntityType.ProjectDepartment && l.EntityType != StudyEntityType.ProjectMember
                    && (l.EntityType != StudyEntityType.Task || visibleTaskIds.Contains(l.EntityId))
                    && (l.EntityType != StudyEntityType.Attachment
                        || !(projectAttachmentIds.Contains(l.EntityId)
                             || (!existingAttachmentIds.Contains(l.EntityId) && l.Title.EndsWith(projectName)))));
            }
            var total = await query.CountAsync();   // يخدمه الفهرس (RequestId, CreatedAt)
            var rows = await query
                .OrderByDescending(l => l.CreatedAt).ThenByDescending(l => l.Id)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(l => new
                {
                    l.Id,
                    l.EntityType,
                    l.EntityId,
                    l.Action,
                    l.Title,
                    l.Details,
                    l.UserId,
                    UserName = l.User.FullName,
                    l.CreatedAt
                })
                .ToListAsync();
            var items = rows.Select(r => new Application.DTOs.Response.CentralStudies.StudyActivityLogDto
            {
                Id = r.Id,
                EntityType = (int)r.EntityType,
                EntityTypeName = Application.Features.CentralStudies.StudyRules.Name(r.EntityType),
                EntityId = r.EntityId,
                Action = (int)r.Action,
                ActionName = Application.Features.CentralStudies.StudyRules.Name(r.Action),
                Title = r.Title,
                Details = r.Details,
                UserId = r.UserId,
                UserName = r.UserName,
                CreatedAt = r.CreatedAt
            }).ToList();
            return (items, total);
        }
    }
}
