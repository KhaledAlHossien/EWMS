using Application.Interfaces.MapLayers;
using Domain.Entities.MapLayers;
using Infrastructure.Persistence.Data;
using Infrastructure.Persistence.Repositories.DeviceInventory;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.MapLayers
{
    /// <summary>سجلات طبقات الخرائط على المواقع (1.2.0)</summary>
    public class MapEntryService : IMapEntryService
    {
        private readonly DataContext _context;

        public MapEntryService(DataContext context) => _context = context;

        private IQueryable<MapEntry> WithDetails() => _context.MapEntries
            .Include(e => e.Layer).ThenInclude(l => l.Fields)
            .Include(e => e.Layer).ThenInclude(l => l.Branch)
            .Include(e => e.Site)
            .Include(e => e.Branch)
            .Include(e => e.Department)
            .Include(e => e.CreatedByUser)
            .Include(e => e.UpdatedByUser)
            .Include(e => e.Files).ThenInclude(f => f.UploadedByUser);

        public Task<MapEntry?> GetByIdAsync(int id) => WithDetails().FirstOrDefaultAsync(e => e.Id == id);

        public Task<List<MapEntry>> GetForSiteAsync(int siteId, EntryScope scope) =>
            WithDetails().AsNoTracking()
                .Where(e => e.SiteId == siteId)
                .Where(scope.Predicate())
                .OrderBy(e => e.Layer.SortOrder).ThenBy(e => e.Layer.Name).ThenBy(e => e.CreatedAt)
                .ToListAsync();

        public Task<bool> ExistsAsync(int layerId, int siteId, int? excludeId) =>
            _context.MapEntries.AnyAsync(e => e.LayerId == layerId && e.SiteId == siteId && e.Id != excludeId);

        public Task<int> CountForLayerAsync(int layerId) => _context.MapEntries.CountAsync(e => e.LayerId == layerId);

        public async Task AddAsync(MapEntry entry, MapEntryFileChanges files)
        {
            _context.MapEntries.Add(entry);
            ApplyFiles(entry, files);
            await SaveAsync();
        }

        public async Task UpdateAsync(MapEntry entry, byte[]? rowVersion, MapEntryFileChanges files)
        {
            if (rowVersion is { Length: > 0 })
                _context.Entry(entry).Property(e => e.RowVersion).OriginalValue = rowVersion;
            ApplyFiles(entry, files);
            await SaveAsync();
        }

        /// <summary>الملفات المعلّقة تُربط بالسجل والمزالة تُحذف (مع محتواها بالحذف المتتالي) — في حفظ السجل نفسه</summary>
        private void ApplyFiles(MapEntry entry, MapEntryFileChanges files)
        {
            foreach (var file in files.Attach) file.Entry = entry;
            foreach (var file in files.Remove) _context.MapEntryFiles.Remove(file);
        }

        public async Task DeleteAsync(MapEntry entry)
        {
            _context.MapEntries.Remove(entry);
            await SaveAsync();
        }

        private Task SaveAsync() => DeviceInventorySave.SaveAsync(_context, "تعارض في بيانات السجل");

        public Task<bool> ExistsForSiteAsync(int siteId) => _context.MapEntries.AnyAsync(e => e.SiteId == siteId);
        public Task<bool> ExistsForDepartmentAsync(int departmentId) => _context.MapEntries.AnyAsync(e => e.DepartmentId == departmentId);
        public Task<bool> ExistsForBranchAsync(int branchId) => _context.MapEntries.AnyAsync(e => e.BranchId == branchId);
        public async Task<bool> ExistsForUserAsync(int userId) =>
            await _context.MapEntries.AnyAsync(e => e.CreatedByUserId == userId || e.UpdatedByUserId == userId)
            || await _context.MapEntryFiles.AnyAsync(f => f.UploadedByUserId == userId);
    }
}
