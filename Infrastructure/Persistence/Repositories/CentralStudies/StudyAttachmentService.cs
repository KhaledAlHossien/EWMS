using Application.Interfaces.CentralStudies;
using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.CentralStudies
{
    public class StudyAttachmentService : StudyRepositoryBase, IStudyAttachmentService
    {
        public StudyAttachmentService(DataContext context) : base(context) { }

        private IQueryable<StudyAttachment> ForOwner(StudyEntityType ownerType, int ownerId) => ownerType switch
        {
            StudyEntityType.Request => _context.StudyAttachments.Where(a => a.RequestId == ownerId),
            StudyEntityType.Assignment => _context.StudyAttachments.Where(a => a.AssignmentId == ownerId),
            StudyEntityType.Response => _context.StudyAttachments.Where(a => a.ResponseId == ownerId),
            StudyEntityType.StartOrder => _context.StudyAttachments.Where(a => a.StartOrderId == ownerId),
            StudyEntityType.Project => _context.StudyAttachments.Where(a => a.ProjectId == ownerId),
            StudyEntityType.Drawing => _context.StudyAttachments.Where(a => a.DrawingId == ownerId),
            StudyEntityType.Version => _context.StudyAttachments.Where(a => a.VersionId == ownerId),
            StudyEntityType.DiwanTransaction => _context.StudyAttachments.Where(a => a.DiwanTransactionId == ownerId),
            _ => _context.StudyAttachments.Where(a => false)
        };

        public async Task<List<StudyAttachment>> GetForOwnerAsync(StudyEntityType ownerType, int ownerId) =>
            await ForOwner(ownerType, ownerId)
                .Include(a => a.AttachmentType).Include(a => a.UploadedBy)
                .OrderByDescending(a => a.UploadedAt).AsNoTracking().ToListAsync();

        public async Task<List<StudyDrawingFileRow>> GetFilesForDrawingsAsync(IReadOnlyCollection<int> drawingIds, IReadOnlyCollection<int> versionIds)
        {
            if (drawingIds.Count == 0 && versionIds.Count == 0) return [];
            var rows = await _context.StudyAttachments
                .Where(a => (a.DrawingId != null && drawingIds.Contains(a.DrawingId.Value)) || (a.VersionId != null && versionIds.Contains(a.VersionId.Value)))
                .Select(a => new StudyDrawingFileRow(a.Id, a.DrawingId, a.VersionId, a.FileName, a.StorageKey, a.Size, a.UploadedAt))
                .ToListAsync();
            return rows.OrderBy(r => r.UploadedAt).ThenBy(r => r.Id).ToList();
        }

        public async Task<List<Application.DTOs.Response.CentralStudies.StudyAttachmentDto>> GetForDrawingsAsync(IReadOnlyCollection<int> drawingIds, IReadOnlyCollection<int> versionIds)
        {
            if (drawingIds.Count == 0 && versionIds.Count == 0) return [];
            var rows = await _context.StudyAttachments
                .Where(a => (a.DrawingId != null && drawingIds.Contains(a.DrawingId.Value)) || (a.VersionId != null && versionIds.Contains(a.VersionId.Value)))
                .Select(a => new
                {
                    a.Id,
                    a.DrawingId,
                    a.VersionId,
                    a.AttachmentTypeId,
                    a.UploadedByUserId,
                    a.FileName,
                    a.ContentType,
                    a.Size,
                    a.UploadedAt,
                    TypeName = a.AttachmentType.Name,
                    UploadedByName = a.UploadedBy.FullName
                })
                .ToListAsync();
            // ترتيب في الذاكرة: لا فرز لصفوف عريضة في SQL
            return rows.OrderBy(r => r.UploadedAt).Select(r => new Application.DTOs.Response.CentralStudies.StudyAttachmentDto
            {
                Id = r.Id,
                OwnerType = (int)(r.DrawingId != null ? StudyEntityType.Drawing : StudyEntityType.Version),
                OwnerId = r.DrawingId ?? r.VersionId ?? 0,
                AttachmentTypeId = r.AttachmentTypeId,
                AttachmentTypeName = r.TypeName,
                FileName = r.FileName,
                ContentType = r.ContentType,
                Size = r.Size,
                Previewable = Application.Features.MapLayers.MapFileRules.IsPreviewable(r.ContentType),
                UploadedByName = r.UploadedByName,
                UploadedAt = r.UploadedAt
            }).ToList();
        }

        public async Task<StudyAttachment?> GetByIdAsync(int id) =>
            await _context.StudyAttachments
                .Include(a => a.AttachmentType).Include(a => a.UploadedBy)
                .FirstOrDefaultAsync(a => a.Id == id);

        public async Task<int> CountForOwnerAsync(StudyEntityType ownerType, int ownerId) =>
            await ForOwner(ownerType, ownerId).CountAsync();

        public async Task<int> CountForOwnerSinceAsync(StudyEntityType ownerType, int ownerId, DateTime since) =>
            await ForOwner(ownerType, ownerId).CountAsync(a => a.UploadedAt > since);

        public async Task AddAsync(StudyAttachment attachment)
        {
            _context.StudyAttachments.Add(attachment);
            await SaveChangesAsync();
        }

        public async Task DeleteAsync(StudyAttachment attachment)
        {
            _context.StudyAttachments.Remove(attachment);
            await SaveChangesAsync();
        }
    }
}
