using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    public class SupervisionBidService : SupervisionRepositoryBase, ISupervisionBidService
    {
        public SupervisionBidService(DataContext context) : base(context) { }

        public Task<SupervisionBid?> GetByIdAsync(int id) =>
            _context.SupervisionBids
                .Include(b => b.Tender.Project).Include(b => b.Tender.Criteria).Include(b => b.Contractor)
                .Include(b => b.Scores).Include(b => b.Answers).Include(b => b.Guarantees)
                .AsSplitQuery()
                .FirstOrDefaultAsync(b => b.Id == id);

        public async Task LoadPricesAsync(SupervisionBid bid)
        {
            await _context.Entry(bid).Collection(b => b.Prices).LoadAsync();
            await _context.Entry(bid.Tender).Collection(t => t.Items).Query().Include(i => i.BoqItem).LoadAsync();
        }

        /// <summary>الأسطر وحدها، ثم التأمينات والمرفقات ومجموع البنود كل منها باستعلام صغير</summary>
        public async Task<List<SupervisionBidDto>> GetForTenderAsync(int tenderId)
        {
            var today = DateTime.Today;
            var rows = await _context.SupervisionBids.AsNoTracking().Where(b => b.TenderId == tenderId).Select(b => new
            {
                Currency = b.Tender.Currency,
                Contractor = new { b.Contractor.Status, b.Contractor.StatusUntil, b.Contractor.StatusReason, b.Contractor.CommercialRegisterExpiry, b.Contractor.UnionMembershipExpiry },
                Dto = new SupervisionBidDto
                {
                    Id = b.Id,
                    TenderId = b.TenderId,
                    ContractorId = b.ContractorId,
                    ContractorName = b.Contractor.Name,
                    ContractorCompany = b.Contractor.CompanyName,
                    Sequence = b.Sequence,
                    ReceivedAt = b.ReceivedAt,
                    DeliveredBy = b.DeliveredBy,
                    ReceivedByName = b.ReceivedBy.FullName,
                    Notes = b.Notes,
                    Status = (int)b.Status,
                    ExclusionReason = b.ExclusionReason,
                    DocsScore = b.DocsScore,
                    TechnicalScore = b.TechnicalScore,
                    Price = b.Price,
                    DurationDays = b.DurationDays,
                    OfferNotes = b.OfferNotes,
                    CreatedAt = b.CreatedAt,
                    UpdatedAt = b.UpdatedAt,
                    RowVersion = b.RowVersion
                }
            }).ToListAsync();
            if (rows.Count == 0) return [];

            var guarantees = (await _context.SupervisionGuarantees.AsNoTracking().Where(g => g.Bid!.TenderId == tenderId)
                .Select(g => new { BidId = g.BidId!.Value, g.Status, g.Form, g.Currency, g.Amount }).ToListAsync()).ToLookup(g => g.BidId);
            var files = await _context.SupervisionAttachments.Where(a => a.Bid!.TenderId == tenderId).GroupBy(a => a.BidId!.Value)
                .Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count);
            var totals = await (
                from price in _context.SupervisionBidPrices
                join item in _context.SupervisionTenderItems on new { price.Bid.TenderId, price.BoqItemId } equals new { item.TenderId, item.BoqItemId }
                where item.TenderId == tenderId
                group Math.Round(item.Quantity * price.UnitPrice, 2) by price.BidId into bid
                select new { bid.Key, Total = bid.Sum() }).ToDictionaryAsync(b => b.Key, b => b.Total);

            foreach (var row in rows)
            {
                var (dto, contractor) = (row.Dto, row.Contractor);
                var held = guarantees[dto.Id].Where(g => g.Status == SupervisionGuaranteeStatus.Held).ToList();
                (dto.GuaranteesCount, dto.AttachmentsCount) = (guarantees[dto.Id].Count(), files.GetValueOrDefault(dto.Id));
                dto.GuaranteeHeld = held.Where(g => g.Currency == row.Currency).Sum(g => g.Amount);
                dto.GuaranteeExempt = held.Any(g => g.Form == SupervisionGuaranteeForm.Exemption);
                dto.ItemsTotal = totals.TryGetValue(dto.Id, out var total) ? total : null;
                if (!SupervisionRules.IsEligible(contractor.Status, contractor.StatusUntil, today))
                    dto.Warnings.Add($"المقاول {SupervisionRules.Name(contractor.Status)}: {contractor.StatusReason}");
                dto.Warnings.AddRange(SupervisionRules.ContractorWarnings(contractor.CommercialRegisterExpiry, contractor.UnionMembershipExpiry, today).Select(w => $"المقاول: {w}"));
            }
            return rows.Select(r => r.Dto).OrderBy(b => b.Sequence).ToList();
        }

        public async Task<List<SupervisionBidScoreDto>> GetScoresAsync(int bidId, int tenderId)
        {
            var given = await _context.SupervisionBidScores.AsNoTracking().Where(s => s.BidId == bidId).ToDictionaryAsync(s => s.CriterionId);
            return (await _context.SupervisionTenderCriteria.AsNoTracking().Where(c => c.TenderId == tenderId).ToListAsync())
                .OrderBy(c => c.Phase).ThenBy(c => c.SortOrder).ThenBy(c => c.Id)
                .Select(c => new SupervisionBidScoreDto
                {
                    CriterionId = c.Id,
                    Phase = (int)c.Phase,
                    Title = c.Title,
                    MaxScore = c.MaxScore,
                    IsMandatory = c.IsMandatory,
                    Score = given.GetValueOrDefault(c.Id)?.Score,
                    Note = given.GetValueOrDefault(c.Id)?.Note
                }).ToList();
        }

        public async Task<List<SupervisionBidPriceDto>> GetPricesAsync(int bidId, int tenderId)
        {
            var prices = await _context.SupervisionBidPrices.AsNoTracking().Where(p => p.BidId == bidId).ToDictionaryAsync(p => p.BoqItemId, p => p.UnitPrice);
            return (await _context.SupervisionTenderItems.AsNoTracking().Where(i => i.TenderId == tenderId)
                    .Select(i => new { i.BoqItemId, i.BoqItem.SortOrder, i.BoqItem.Code, i.BoqItem.Description, i.BoqItem.Unit, i.Quantity }).ToListAsync())
                .OrderBy(i => i.SortOrder).ThenBy(i => i.BoqItemId)
                .Select(i => new SupervisionBidPriceDto
                {
                    BoqItemId = i.BoqItemId,
                    Code = i.Code,
                    Description = i.Description,
                    Unit = i.Unit,
                    Quantity = i.Quantity,
                    UnitPrice = prices.TryGetValue(i.BoqItemId, out var price) ? price : null
                }).ToList();
        }

        public async Task<int> NextSequenceAsync(int tenderId) =>
            (await _context.SupervisionBids.Where(b => b.TenderId == tenderId).MaxAsync(b => (int?)b.Sequence) ?? 0) + 1;

        public async Task<bool> HasContentAsync(int id) =>
            await _context.SupervisionGuarantees.AnyAsync(g => g.BidId == id) || await _context.SupervisionAttachments.AnyAsync(a => a.BidId == id);

        public async Task AddAsync(SupervisionBid bid)
        {
            _context.SupervisionBids.Add(bid);
            await SaveChangesAsync();
        }

        public async Task UpdateAsync(SupervisionBid bid, byte[]? expectedRowVersion = null)
        {
            ExpectVersion(bid, expectedRowVersion);
            await SaveChangesAsync();
        }

        public async Task DeleteAsync(SupervisionBid bid)
        {
            _context.SupervisionBids.Remove(bid);
            await SaveChangesAsync();
        }
    }
}
