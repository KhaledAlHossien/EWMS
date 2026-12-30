using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    public class SupervisionActivityLogService : SupervisionRepositoryBase, ISupervisionActivityLogService
    {
        public SupervisionActivityLogService(DataContext context) : base(context) { }

        /// <summary>
        /// السطر يُكتب بعد حفظ العملية نفسها، فتعارض لحظي مع مستخدم آخر لا يُظهرها كأنها فشلت: يُعاد حفظه إن أوقفته القاعدة، ولا سطر
        /// لمشروع حُذف في اللحظة نفسها (سجله يُحذف معه).
        /// </summary>
        public async Task AddAsync(SupervisionActivityLog log)
        {
            _context.SupervisionActivityLogs.Add(log);
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    await _context.SaveChangesAsync();
                    return;
                }
                catch (Exception ex) when (attempt < 5 && IsDeadlock(ex))
                {
                    // السطر ما زال في المتتبّع كإضافة، فيُحفظ في المحاولة التالية
                }
                catch (DbUpdateException ex) when (log.ProjectId != null && ex.InnerException is SqlException { Number: 547 })
                {
                    _context.Entry(log).State = EntityState.Detached;
                    return;
                }
            }
        }

        private static async Task<(List<SupervisionActivityLogDto> Items, int Total)> PageAsync(IQueryable<SupervisionActivityLog> query, int page, int pageSize)
        {
            var total = await query.CountAsync();
            var rows = await query.AsNoTracking()
                .OrderByDescending(l => l.CreatedAt).ThenByDescending(l => l.Id)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(l => new SupervisionActivityLogDto
                {
                    Id = l.Id,
                    EntityType = (int)l.EntityType,
                    EntityId = l.EntityId,
                    Action = (int)l.Action,
                    Title = l.Title,
                    Details = l.Details,
                    UserId = l.UserId,
                    UserName = l.User.FullName,
                    CreatedAt = l.CreatedAt
                })
                .ToListAsync();
            foreach (var row in rows)
            {
                row.EntityTypeName = SupervisionRules.Name((SupervisionEntityType)row.EntityType);
                row.ActionName = SupervisionRules.Name((SupervisionLogAction)row.Action);
            }
            return (rows, total);
        }

        public Task<(List<SupervisionActivityLogDto> Items, int Total)> GetForProjectAsync(int projectId, int page, int pageSize) =>
            PageAsync(_context.SupervisionActivityLogs.Where(l => l.ProjectId == projectId), page, pageSize);

        public Task<(List<SupervisionActivityLogDto> Items, int Total)> GetForEntityAsync(SupervisionEntityType type, int entityId, int page, int pageSize) =>
            PageAsync(_context.SupervisionActivityLogs.Where(l => l.EntityType == type && l.EntityId == entityId), page, pageSize);

        public async Task<(List<SupervisionActivityLogDto> Items, int Total)> GetForDocumentAsync(int documentId, int page, int pageSize)
        {
            var files = await _context.SupervisionAttachments.Where(a => a.DocumentId == documentId).Select(a => a.Id).ToListAsync();
            return files.Count == 0
                ? await GetForEntityAsync(SupervisionEntityType.Document, documentId, page, pageSize)
                : await PageAsync(_context.SupervisionActivityLogs.Where(l => (l.EntityType == SupervisionEntityType.Document && l.EntityId == documentId)
                    || (l.EntityType == SupervisionEntityType.Attachment && files.Contains(l.EntityId))), page, pageSize);
        }

        public async Task<(string? Details, DateTime CreatedAt)?> GetLastAsync(SupervisionEntityType type, int entityId, SupervisionLogAction action)
        {
            var row = await _context.SupervisionActivityLogs.AsNoTracking()
                .Where(l => l.EntityType == type && l.EntityId == entityId && l.Action == action)
                .OrderByDescending(l => l.CreatedAt).ThenByDescending(l => l.Id)
                .Select(l => new { l.Details, l.CreatedAt })
                .FirstOrDefaultAsync();
            return row == null ? null : (row.Details, row.CreatedAt);
        }
    }
}
