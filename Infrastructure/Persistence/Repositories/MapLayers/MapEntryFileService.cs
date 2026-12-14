using Application.Interfaces.MapLayers;
using Domain.Entities.MapLayers;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.MapLayers
{
    /// <summary>ملفات حقول «ملفات» (1.2.0): البيانات في MapEntryFiles، والمحتوى في MapEntryFileContents أو في مجلد المرفقات (StorageKey)</summary>
    public class MapEntryFileService : IMapEntryFileService
    {
        private readonly DataContext _context;

        public MapEntryFileService(DataContext context) => _context = context;

        public async Task AddPendingAsync(MapEntryFile file, byte[]? data)
        {
            if (data != null) file.Content = new MapEntryFileContent { Data = data };
            _context.MapEntryFiles.Add(file);
            await _context.SaveChangesAsync();
        }

        public Task<List<MapEntryFile>> GetByIdsAsync(IReadOnlyCollection<int> ids) =>
            _context.MapEntryFiles.Where(f => ids.Contains(f.Id)).ToListAsync();

        public Task<MapEntryFile?> GetByIdAsync(int id) =>
            _context.MapEntryFiles.Include(f => f.Entry).Include(f => f.UploadedByUser).FirstOrDefaultAsync(f => f.Id == id);

        public Task<byte[]?> GetDataAsync(int id) =>
            _context.MapEntryFileContents.AsNoTracking().Where(c => c.FileId == id).Select(c => c.Data).FirstOrDefaultAsync();

        public async Task DeleteAsync(MapEntryFile file)
        {
            _context.MapEntryFiles.Remove(file);
            await _context.SaveChangesAsync();
        }

        public Task<int> DeletePendingBeforeAsync(DateTime cutoffUtc) =>
            _context.MapEntryFiles.Where(f => f.EntryId == null && f.UploadedAt < cutoffUtc).ExecuteDeleteAsync();
    }
}
