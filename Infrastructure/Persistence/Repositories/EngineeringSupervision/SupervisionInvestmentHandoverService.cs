using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    public class SupervisionInvestmentHandoverService : SupervisionRepositoryBase, ISupervisionInvestmentHandoverService
    {
        public SupervisionInvestmentHandoverService(DataContext context) : base(context) { }

        public Task<Dictionary<int, SupervisionInvestmentHandoverDto>> GetDtosAsync(IReadOnlyCollection<int> ids) =>
            _context.SupervisionInvestmentHandovers.AsNoTracking().Where(h => ids.Contains(h.DocumentId))
                .Select(h => new
                {
                    h.DocumentId,
                    Dto = new SupervisionInvestmentHandoverDto
                    {
                        IsFinal = h.IsFinal,
                        Works = h.Works,
                        Condition = h.Condition,
                        DelivererName = h.DelivererName,
                        DelivererTitle = h.DelivererTitle,
                        ReceiverName = h.ReceiverName,
                        ReceiverTitle = h.ReceiverTitle
                    }
                })
                .ToDictionaryAsync(h => h.DocumentId, h => h.Dto);
    }
}
