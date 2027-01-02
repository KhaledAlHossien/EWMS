using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    public class SupervisionTenderSessionService : ISupervisionTenderSessionService
    {
        private readonly DataContext _context;

        public SupervisionTenderSessionService(DataContext context) => _context = context;

        public async Task<Dictionary<int, SupervisionTenderSessionDto>> GetDtosAsync(IReadOnlyCollection<int> ids) =>
            (await _context.SupervisionTenderSessions.AsNoTracking().Where(s => ids.Contains(s.DocumentId))
                .Select(s => new
                {
                    s.DocumentId,
                    Dto = new SupervisionTenderSessionDto
                    {
                        Phase = (int)s.Phase,
                        Currency = (int)s.Document.Tender!.Currency,
                        CommitteeDocumentId = s.CommitteeDocumentId,
                        CommitteeNumber = s.CommitteeDocument.PaperNumber ?? s.CommitteeDocument.Number,
                        CommitteeDate = s.CommitteeDocument.DocumentDate,
                        CommitteeValidUntil = s.CommitteeDocument.ValidUntil,
                        CommitteeStatus = (int)s.CommitteeDocument.Status,
                        HeldAt = s.HeldAt,
                        Place = s.Place,
                        ObserverName = s.ObserverName,
                        CountMatches = s.CountMatches,
                        NoBanned = s.NoBanned,
                        NoKinship = s.NoKinship,
                        RecommendedBidId = s.RecommendedBidId,
                        RecommendedName = s.RecommendedBid == null ? null : s.RecommendedBid.Contractor.Name,
                        IsUnanimous = s.IsUnanimous,
                        OpenedInOrder = s.OpenedInOrder,
                        PricesVerified = s.PricesVerified
                    }
                })
                .ToListAsync())
            .ToDictionary(s => s.DocumentId, s => s.Dto);

        public Task<List<SupervisionTenderSessionResult>> GetResultsAsync(int documentId) =>
            _context.SupervisionTenderSessionResults.AsNoTracking().Where(r => r.SessionDocumentId == documentId).ToListAsync();

        public async Task ClearResultsAsync(int documentId) =>
            _context.SupervisionTenderSessionResults.RemoveRange(await _context.SupervisionTenderSessionResults.Where(r => r.SessionDocumentId == documentId).ToListAsync());

        public async Task<int?> FindCommitteeAsync(int branchId, SupervisionDocumentKind kind, DateTime day) =>
            (await _context.SupervisionDocuments.AsNoTracking()
                .Where(d => d.BranchId == branchId && d.Kind == kind && d.Status != SupervisionDocumentStatus.Cancelled
                    && d.DocumentDate <= day.Date && (d.ValidUntil == null || d.ValidUntil >= day.Date))
                .Select(d => new { d.Id, d.Status }).ToListAsync())
            .OrderByDescending(d => d.Status == SupervisionDocumentStatus.Archived).ThenByDescending(d => d.Id)
            .Select(d => (int?)d.Id).FirstOrDefault();

        public Task<SupervisionDocument?> GetCommitteeAsync(int documentId, int branchId, SupervisionDocumentKind kind) =>
            _context.SupervisionDocuments.Include(d => d.Members).ThenInclude(m => m.User)
                .FirstOrDefaultAsync(d => d.Id == documentId && d.BranchId == branchId && d.Kind == kind && d.Status != SupervisionDocumentStatus.Cancelled);

        public async Task<List<SupervisionCommitteeMember>> GetMembersAsync(int tenderId, SupervisionDocumentKind committee, int exceptDocumentId)
        {
            var sessions = await _context.SupervisionTenderSessions.AsNoTracking()
                .Where(s => s.Document.TenderId == tenderId && s.CommitteeDocument.Kind == committee && s.DocumentId != exceptDocumentId
                    && s.Document.Status != SupervisionDocumentStatus.Cancelled)
                .Select(s => new { s.DocumentId, s.CommitteeDocumentId }).ToListAsync();
            var ids = sessions.SelectMany(s => new[] { s.DocumentId, s.CommitteeDocumentId }).Distinct().ToList();
            return ids.Count == 0 ? []
                : await _context.SupervisionCommitteeMembers.AsNoTracking().Include(m => m.User).Where(m => ids.Contains(m.DocumentId)).ToListAsync();
        }
    }
}
