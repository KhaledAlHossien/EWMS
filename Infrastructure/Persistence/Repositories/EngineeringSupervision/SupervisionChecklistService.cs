using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    public class SupervisionChecklistService : ISupervisionChecklistService
    {
        private readonly DataContext _context;

        public SupervisionChecklistService(DataContext context) => _context = context;

        public Task<List<SupervisionChecklistAnswerDto>> GetForBidAsync(int bidId) =>
            CardAsync(SupervisionChecklist.ContractorRequirements, _context.SupervisionChecklistAnswers.Where(a => a.BidId == bidId));

        public Task<List<SupervisionChecklistAnswerDto>> GetForContractAsync(int contractId) =>
            CardAsync(SupervisionChecklist.ContractSigning, _context.SupervisionChecklistAnswers.Where(a => a.ContractId == contractId));

        private async Task<List<SupervisionChecklistAnswerDto>> CardAsync(SupervisionChecklist list, IQueryable<SupervisionChecklistAnswer> query)
        {
            var answers = await query.AsNoTracking().ToDictionaryAsync(a => a.ItemId);
            return (await _context.SupervisionChecklistItems.AsNoTracking().Where(i => i.List == list).ToListAsync())
                .Where(i => i.IsActive || answers.ContainsKey(i.Id))
                .OrderBy(i => i.SortOrder).ThenBy(i => i.Id)
                .Select(i => new SupervisionChecklistAnswerDto
                {
                    ItemId = i.Id,
                    Text = i.Text,
                    IsAvailable = answers.GetValueOrDefault(i.Id)?.IsAvailable,
                    Note = answers.GetValueOrDefault(i.Id)?.Note
                }).ToList();
        }

        public async Task<HashSet<int>> GetActiveItemIdsAsync(SupervisionChecklist list) =>
            [.. await _context.SupervisionChecklistItems.Where(i => i.List == list && i.IsActive).Select(i => i.Id).ToListAsync()];

        public Task LoadAnswersAsync(SupervisionContract contract) => _context.Entry(contract).Collection(c => c.Answers).LoadAsync();
    }
}
