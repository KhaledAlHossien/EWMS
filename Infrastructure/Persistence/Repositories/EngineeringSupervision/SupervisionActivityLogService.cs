using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    public class SupervisionActivityLogService : ISupervisionActivityLogService
    {
        private readonly DataContext _context;

        public SupervisionActivityLogService(DataContext context) => _context = context;

        public async Task AddAsync(SupervisionActivityLog log)
        {
            _context.SupervisionActivityLogs.Add(log);
            await _context.SaveChangesAsync();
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
