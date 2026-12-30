using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Features.MapLayers;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    public class SupervisionAttachmentService : SupervisionRepositoryBase, ISupervisionAttachmentService
    {
        public SupervisionAttachmentService(DataContext context) : base(context) { }

        private IQueryable<SupervisionAttachment> ForOwner(SupervisionEntityType ownerType, int ownerId) => ownerType switch
        {
            SupervisionEntityType.Project => _context.SupervisionAttachments.Where(a => a.ProjectId == ownerId),
            SupervisionEntityType.Contract => _context.SupervisionAttachments.Where(a => a.ContractId == ownerId),
            SupervisionEntityType.Contractor => _context.SupervisionAttachments.Where(a => a.ContractorId == ownerId),
            SupervisionEntityType.Guarantee => _context.SupervisionAttachments.Where(a => a.GuaranteeId == ownerId),
            SupervisionEntityType.Document => _context.SupervisionAttachments.Where(a => a.DocumentId == ownerId),
            SupervisionEntityType.Tender => _context.SupervisionAttachments.Where(a => a.TenderId == ownerId),
            SupervisionEntityType.Bid => _context.SupervisionAttachments.Where(a => a.BidId == ownerId),
            _ => _context.SupervisionAttachments.Where(a => false)
        };

        private static async Task<List<SupervisionAttachmentDto>> RowsAsync(IQueryable<SupervisionAttachment> query) =>
            (await query.AsNoTracking()
                .Select(a => new
                {
                    a.Id,
                    a.ProjectId,
                    a.ContractId,
                    a.ContractorId,
                    a.GuaranteeId,
                    a.DocumentId,
                    a.TenderId,
                    a.BidId,
                    a.FindingId,
                    FindingRefNumber = a.Finding == null ? (int?)null : a.Finding.RefNumber,
                    a.Kind,
                    a.Caption,
                    a.FileName,
                    a.ContentType,
                    a.Size,
                    UploadedByName = a.UploadedBy.FullName,
                    a.UploadedAt
                })
                .ToListAsync())
            .Select(a => new SupervisionAttachmentDto
            {
                Id = a.Id,
                OwnerType = (int)(a.ProjectId != null ? SupervisionEntityType.Project
                    : a.ContractId != null ? SupervisionEntityType.Contract
                    : a.ContractorId != null ? SupervisionEntityType.Contractor
                    : a.GuaranteeId != null ? SupervisionEntityType.Guarantee
                    : a.TenderId != null ? SupervisionEntityType.Tender
                    : a.BidId != null ? SupervisionEntityType.Bid
                    : SupervisionEntityType.Document),
                OwnerId = a.ProjectId ?? a.ContractId ?? a.ContractorId ?? a.GuaranteeId ?? a.TenderId ?? a.BidId ?? a.DocumentId ?? 0,
                FindingId = a.FindingId,
                FindingRefNumber = a.FindingRefNumber,
                Kind = (int)a.Kind,
                KindName = SupervisionRules.Name(a.Kind),
                Caption = a.Caption,
                FileName = a.FileName,
                ContentType = a.ContentType,
                Size = a.Size,
                Previewable = MapFileRules.IsPreviewable(a.ContentType),
                UploadedByName = a.UploadedByName,
                UploadedAt = a.UploadedAt
            })
            .OrderByDescending(a => a.UploadedAt).ThenByDescending(a => a.Id)
            .ToList();

        public Task<List<SupervisionAttachmentDto>> GetForOwnerAsync(SupervisionEntityType ownerType, int ownerId) =>
            RowsAsync(ForOwner(ownerType, ownerId));

        public Task<List<SupervisionAttachmentDto>> GetForFindingAsync(int findingId) =>
            RowsAsync(_context.SupervisionAttachments.Where(a => a.FindingId == findingId));

        public async Task<SupervisionAttachmentDto?> GetDtoAsync(int id) =>
            (await RowsAsync(_context.SupervisionAttachments.Where(a => a.Id == id))).FirstOrDefault();

        public Task<SupervisionAttachment?> GetByIdAsync(int id) =>
            _context.SupervisionAttachments.FirstOrDefaultAsync(a => a.Id == id);

        public Task<int> CountForOwnerAsync(SupervisionEntityType ownerType, int ownerId) => ForOwner(ownerType, ownerId).CountAsync();

        public Task<int> CountForDocumentAsync(int documentId, SupervisionAttachmentKind kind) =>
            _context.SupervisionAttachments.CountAsync(a => a.DocumentId == documentId && a.Kind == kind);

        public async Task AddAsync(SupervisionAttachment attachment)
        {
            _context.SupervisionAttachments.Add(attachment);
            await SaveChangesAsync();
        }

        /// <summary>المرفق متتبَّع (GetByIdAsync)</summary>
        public Task UpdateAsync(SupervisionAttachment attachment) => SaveChangesAsync();

        public async Task DeleteAsync(SupervisionAttachment attachment)
        {
            _context.SupervisionAttachments.Remove(attachment);
            await SaveChangesAsync();
        }
    }
}
