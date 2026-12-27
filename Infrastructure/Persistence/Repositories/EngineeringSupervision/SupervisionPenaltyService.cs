using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    public class SupervisionPenaltyService : SupervisionRepositoryBase, ISupervisionPenaltyService
    {
        public SupervisionPenaltyService(DataContext context) : base(context) { }

        public async Task<Dictionary<int, SupervisionPenaltyDto>> GetDtosAsync(IReadOnlyCollection<int> ids) =>
            (await _context.SupervisionPenalties.AsNoTracking().Where(p => ids.Contains(p.DocumentId))
                .Select(p => new
                {
                    p.DocumentId,
                    Dto = new SupervisionPenaltyDto
                    {
                        DelayFrom = p.DelayFrom,
                        DelayTo = p.DelayTo,
                        CalendarDays = p.CalendarDays,
                        FridayDays = p.FridayDays,
                        JustifiedDays = p.JustifiedDays,
                        DailyPercent = p.DailyPercent,
                        DoublesEveryDays = p.DoublesEveryDays,
                        CapPercent = p.CapPercent,
                        AppliedPercent = p.AppliedPercent,
                        ContractValue = p.ContractValue,
                        StatementsTotal = p.StatementsTotal,
                        BaseAmount = p.BaseAmount,
                        Amount = p.Amount,
                        Currency = (int)p.Document.Contract!.Currency
                    }
                })
                .ToListAsync())
            .ToDictionary(p => p.DocumentId, p => p.Dto);
    }
}
