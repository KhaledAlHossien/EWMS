using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    public class SupervisionTenderAwardService : ISupervisionTenderAwardService
    {
        private readonly DataContext _context;

        public SupervisionTenderAwardService(DataContext context) => _context = context;

        public async Task<Dictionary<int, SupervisionTenderAwardDto>> GetDtosAsync(IReadOnlyCollection<int> ids) =>
            (await _context.SupervisionTenderAwards.AsNoTracking().Where(a => ids.Contains(a.DocumentId))
                .Select(a => new
                {
                    a.DocumentId,
                    Dto = new SupervisionTenderAwardDto
                    {
                        SessionDocumentId = a.SessionDocumentId,
                        SessionNumber = a.Session.Document.PaperNumber ?? a.Session.Document.Number,
                        SessionHeldAt = a.Session.HeldAt,
                        BidId = a.BidId,
                        WinnerName = a.Bid.Contractor.Name,
                        WinnerCompany = a.Bid.Contractor.CompanyName,
                        OfferPrice = a.Bid.Price,
                        OfferDurationDays = a.Bid.DurationDays,
                        IsRecommended = a.Session.RecommendedBidId == a.BidId,
                        ReserveBidId = a.ReserveBidId,
                        ReserveName = a.ReserveBid == null ? null : a.ReserveBid.Contractor.Name,
                        Value = a.Value,
                        DurationDays = a.DurationDays,
                        Currency = (int)a.Bid.Tender.Currency
                    }
                })
                .ToListAsync())
            .ToDictionary(a => a.DocumentId, a => a.Dto);

        public Task<SupervisionTenderSession?> GetFinancialSessionAsync(int tenderId) =>
            _context.SupervisionTenderSessions.Include(s => s.Document).Where(s => s.Document.TenderId == tenderId && s.Phase == SupervisionTenderPhase.Financial
                    && s.Document.Status == SupervisionDocumentStatus.Archived)
                .OrderByDescending(s => s.DocumentId).FirstOrDefaultAsync();

        public Task<SupervisionTenderAward?> GetCurrentAsync(int tenderId) =>
            _context.SupervisionTenderAwards.AsNoTracking().Where(a => a.Document.TenderId == tenderId && a.Document.Status == SupervisionDocumentStatus.Archived
                    && a.Bid.Status == SupervisionBidStatus.Awarded)
                .OrderByDescending(a => a.DocumentId).FirstOrDefaultAsync();
    }
}
