using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    public class SupervisionSettingsService : SupervisionRepositoryBase, ISupervisionSettingsService
    {
        public SupervisionSettingsService(DataContext context) : base(context) { }

        public Task<SupervisionSettings?> GetAsync(int branchId) =>
            _context.SupervisionSettings.Include(s => s.UpdatedBy).FirstOrDefaultAsync(s => s.BranchId == branchId);

        public async Task SaveAsync(SupervisionSettings settings, bool isNew, byte[]? expectedRowVersion = null)
        {
            if (isNew) _context.SupervisionSettings.Add(settings);
            else ExpectVersion(settings, expectedRowVersion);
            await SaveChangesAsync();
        }
    }
}
